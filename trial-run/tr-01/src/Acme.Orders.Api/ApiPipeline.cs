using System.Net;
using System.Text.Json;
using Acme.Orders.Api.Middleware;
using Acme.Orders.Api.Products;
using Acme.Orders.Api.Security;
using Acme.Orders.Api.Settings;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api;

public static class ApiPipeline
{
    /// <summary>Builds the request pipeline. Do not reorder.</summary>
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
        app.UseCors("Default");
        app.UseDocumentationPage();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapApi();
        return app;
    }

    /// <summary>Maps health, documentation, development and versioned endpoints.</summary>
    public static WebApplication MapApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Liveness tests the process only. Readiness tests the database and other dependencies.
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
        app.MapHealthChecks(
                "/health/ready",
                new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready"), ResponseWriter = WriteReadinessAsync })
            .AllowAnonymous();

        if (IsDocumentationEnabled(app))
        {
            app.MapOpenApi().AllowAnonymous();
        }

        if (app.Environment.IsDevelopment())
        {
            app.MapDevelopmentToken();
        }

        app.MapProducts();
        return app;
    }

    /// <summary>Swagger UI with one entry per API version (version selector). Off in Production unless enabled.</summary>
    private static void UseDocumentationPage(this WebApplication app)
    {
        if (!IsDocumentationEnabled(app))
        {
            return;
        }

        app.UseSwaggerUI(options =>
        {
            var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
            foreach (var description in provider.ApiVersionDescriptions)
            {
                options.SwaggerEndpoint($"/openapi/{description.GroupName}.json", description.GroupName);
            }
        });
    }

    private static bool IsDocumentationEnabled(WebApplication app) =>
        app.Environment.IsDevelopment() || app.Services.GetRequiredService<IOptions<DocumentationSettings>>().Value.Enabled;

    private static void MapDevelopmentToken(this WebApplication app)
    {
        app.MapPost(
                "/dev/token",
                (DevTokenRequest request, DevTokenService tokens, IOptions<AuthenticationSettings> auth) =>
                {
                    var settings = auth.Value;
                    var token = tokens.Issue(
                        settings.Authority,
                        request.Audience ?? settings.Audience,
                        request.Subject,
                        request.Permissions ?? [],
                        TimeSpan.FromSeconds(request.ExpiresInSeconds ?? 3600));
                    return Results.Ok(new { accessToken = token });
                })
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    /// <summary>Detailed readiness output goes only to internal callers (loopback or private network).</summary>
    private static async Task WriteReadinessAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        if (!IsInternal(context.Connection.RemoteIpAddress))
        {
            await context.Response.WriteAsync(JsonSerializer.Serialize(new { status = report.Status.ToString() }));
            return;
        }

        var detail = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString(), description = e.Value.Description }),
        };
        await context.Response.WriteAsync(JsonSerializer.Serialize(detail));
    }

    private static bool IsInternal(IPAddress? address)
    {
        if (address is null || IPAddress.IsLoopback(address))
        {
            return true;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        var bytes = address.GetAddressBytes();
        return bytes.Length == 4
            && (bytes[0] == 10 || (bytes[0] == 172 && bytes[1] is >= 16 and <= 31) || (bytes[0] == 192 && bytes[1] == 168));
    }
}
