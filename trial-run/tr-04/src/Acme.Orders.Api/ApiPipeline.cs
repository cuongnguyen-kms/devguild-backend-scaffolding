using System.Net;
using System.Text.Json;
using Acme.Orders.Api.Auth;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Products;
using Acme.Orders.Api.Settings;
using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Acme.Orders.Api;

public static class ApiPipeline
{
    public static WebApplication UseApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var documentation = app.Services.GetRequiredService<IOptions<DocumentationSettings>>().Value;
        var documentationOn = documentation.Enabled;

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
        if (documentationOn)
        {
            app.UseSwaggerUI(o =>
            {
                var provider = app.Services.GetRequiredService<IApiVersionDescriptionProvider>();
                foreach (var d in provider.ApiVersionDescriptions)
                {
                    o.SwaggerEndpoint($"/openapi/{d.GroupName}.json", d.GroupName);
                }
            });
        }

        app.UseAuthentication();
        app.UseRateLimiter();
        app.UseAuthorization();
        app.MapApi(documentationOn);
        return app;
    }

    private static void MapApi(this WebApplication app, bool documentationOn)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false })
            .AllowAnonymous();
        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = c => c.Tags.Contains("ready"),
            ResponseWriter = WriteReadinessAsync,
        }).AllowAnonymous();

        if (documentationOn)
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
    }

    private static Task WriteReadinessAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var detailed = IsInternal(context.Connection.RemoteIpAddress);
        object body = detailed
            ? new
            {
                status = report.Status.ToString(),
                checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString(), description = e.Value.Description }),
            }
            : new { status = report.Status.ToString() };
        return context.Response.WriteAsync(JsonSerializer.Serialize(body), context.RequestAborted);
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

        var b = address.GetAddressBytes();
        return b.Length == 4 && (b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168));
    }
}
