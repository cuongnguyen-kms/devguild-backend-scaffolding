using Acme.Orders.Api.Health;
using Acme.Orders.Api.Middleware;
using Acme.Orders.Api.Products;
using Acme.Orders.Api.Security;
using Acme.Orders.Api.Settings;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api;

public static class ApiPipeline
{
    /// <summary>Builds the request pipeline in the required order. Do not reorder.</summary>
    public static WebApplication UseApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseMiddleware<CorrelationMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseRequestTimeouts();
        if (!app.Environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        app.UseMiddleware<SecurityHeadersMiddleware>();
        app.UseRateLimiter();
        app.UseCors(DependencyInjection.CorsPolicy);
        if (DocumentationEnabled(app))
        {
            app.UseSwaggerUI(o =>
            {
                var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                foreach (var description in provider.ApiVersionDescriptions)
                {
                    o.SwaggerEndpoint($"/openapi/{description.GroupName}.json", description.GroupName);
                }
            });
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapApi();
        return app;
    }

    /// <summary>Maps the health, development token, OpenAPI document and versioned endpoints.</summary>
    public static WebApplication MapApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Liveness tests the process only. It is final and does not change in later passes.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = c => c.Tags.Contains("ready"),
            ResponseWriter = ReadinessResponseWriter.WriteAsync,
        }).AllowAnonymous();

        if (DocumentationEnabled(app))
        {
            app.MapOpenApi().AllowAnonymous();
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapPost("/dev/token", (DevTokenRequest r, DevTokenService tokens, IOptions<AuthenticationSettings> auth) =>
                    Results.Ok(new
                    {
                        accessToken = tokens.Issue(
                            auth.Value.Authority,
                            r.Audience ?? auth.Value.Audience,
                            r.Subject,
                            r.Permissions ?? [],
                            TimeSpan.FromSeconds(r.ExpiresInSeconds ?? 3600)),
                    }))
                .AllowAnonymous()
                .ExcludeFromDescription();
        }

        app.MapProducts();
        return app;
    }

    private static bool DocumentationEnabled(WebApplication app) =>
        app.Services.GetRequiredService<IOptions<DocumentationSettings>>().Value.Enabled;
}
