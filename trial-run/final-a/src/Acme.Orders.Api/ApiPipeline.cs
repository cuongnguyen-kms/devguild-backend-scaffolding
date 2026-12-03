using Acme.Orders.Api.Auth;
using Acme.Orders.Api.Health;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Products;
using Acme.Orders.Api.Settings;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api;

public static class ApiPipeline
{
    public static WebApplication UseApi(this WebApplication app)
    {
        var documentationEnabled = app.Services.GetRequiredService<IOptions<DocumentationSettings>>().Value.Enabled;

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
        app.UseCors("Default");
        if (documentationEnabled)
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
        app.UseRateLimiter();
        app.UseAuthorization();
        app.UseMiddleware<RequestBufferingMiddleware>();
        app.MapApi(documentationEnabled);
        return app;
    }

    public static WebApplication MapApi(this WebApplication app, bool documentationEnabled)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = c => c.Tags.Contains("ready"),
            ResponseWriter = ReadinessWriter.WriteReadinessAsync,
        }).AllowAnonymous();

        if (app.Environment.IsDevelopment())
        {
            app.MapDevToken();
        }

        app.MapProducts();

        if (documentationEnabled)
        {
            app.MapOpenApi().AllowAnonymous();
        }

        return app;
    }
}
