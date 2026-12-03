using Acme.Orders.Api.Auth;
using Acme.Orders.Api.Health;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Products;
using Acme.Orders.Api.Settings;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Acme.Orders.Api;

public static class ApiPipeline
{
    public static WebApplication UseApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var documentationEnabled = app.Configuration.GetValue<bool>($"{DocumentationSettings.SectionName}:Enabled");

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
            app.UseSwaggerUI(options =>
            {
                var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                foreach (var description in provider.ApiVersionDescriptions)
                {
                    options.SwaggerEndpoint($"/openapi/{description.GroupName}.json", description.GroupName);
                }
            });
        }

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.UseMiddleware<RequestBufferingMiddleware>();
        app.MapApi();
        return app;
    }

    public static WebApplication MapApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = ReadinessWriter.WriteReadinessAsync,
        }).AllowAnonymous();

        if (app.Environment.IsDevelopment())
        {
            app.MapDevToken();
        }

        if (app.Configuration.GetValue<bool>($"{DocumentationSettings.SectionName}:Enabled"))
        {
            app.MapOpenApi().AllowAnonymous();
        }

        app.MapProducts();
        return app;
    }
}
