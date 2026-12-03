using System.Globalization;
using System.Threading.RateLimiting;
using Acme.Orders.Api.Errors;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Security;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application;
using Acme.Orders.Application.Common;
using Asp.Versioning;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Acme.Orders.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        AddSettings(services);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<ICorrelationContext, HttpCorrelationContext>();

        // Error format (API04) and error handling.
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] =
                    System.Diagnostics.Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
                context.ProblemDetails.Extensions["correlationId"] =
                    context.HttpContext.Items[Middleware.CorrelationMiddleware.Header];
            });

        services.AddValidatorsFromAssemblyContaining<ApplicationAssemblyMarker>();

        AddVersioningAndDocumentation(services);
        AddSecurity(services);
        AddRateLimiting(services);
        AddCors(services);
        AddLimitsAndShutdown(services);
        AddTelemetry(services);

        services.AddHealthChecks();

        return services;
    }

    private static void AddSettings(IServiceCollection services)
    {
        AddValidated<AuthenticationSettings>(services, AuthenticationSettings.SectionName);
        AddValidated<RateLimitSettings>(services, RateLimitSettings.SectionName);
        AddValidated<LimitsSettings>(services, LimitsSettings.SectionName);
        AddValidated<ShutdownSettings>(services, ShutdownSettings.SectionName);
        services.AddOptions<CorsSettings>().BindConfiguration(CorsSettings.SectionName);
        services.AddOptions<DocumentationSettings>().BindConfiguration(DocumentationSettings.SectionName);
        services.AddOptions<DeprecationSettings>().BindConfiguration(DeprecationSettings.SectionName);
        services.AddOptions<SecretsSettings>()
            .BindConfiguration(SecretsSettings.SectionName)
            .Validate<IHostEnvironment>(
                (s, env) => env.IsDevelopment()
                    || (!string.IsNullOrWhiteSpace(s.SecretName) && !string.IsNullOrWhiteSpace(s.Region)),
                "Secrets:SecretName and Secrets:Region are required outside Development.")
            .ValidateOnStart();
    }

    private static void AddValidated<T>(IServiceCollection services, string section)
        where T : class
    {
        services.AddOptions<T>()
            .BindConfiguration(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
    }

    private static void AddVersioningAndDocumentation(IServiceCollection services)
    {
        services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = false;
                options.ReportApiVersions = true;
                options.ApiVersionReader = new UrlSegmentApiVersionReader();
            })
            .AddApiExplorer(options => options.GroupNameFormat = "'v'V");

        // One OpenAPI document per API version. Each declares the bearer scheme (error responses come from the endpoints).
        services.AddOpenApi("v1", options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                ["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                },
            };
            document.Security =
            [
                new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] },
            ];

            // The URL segment holds the version: publish the concrete path (/api/v1/...) and drop the version parameter.
            var paths = new OpenApiPaths();
            foreach (var (path, item) in document.Paths)
            {
                foreach (var operation in item.Operations?.Values.ToList() ?? [])
                {
                    var version = operation.Parameters?.FirstOrDefault(p => p.Name == "version");
                    if (version is not null)
                    {
                        operation.Parameters!.Remove(version);
                    }
                }

                paths[path.Replace("v{version}", "v1", StringComparison.Ordinal)] = item;
            }

            document.Paths = paths;
            return Task.CompletedTask;
        }));
    }

    private static void AddSecurity(IServiceCollection services)
    {
        services.AddSingleton<DevTokenService>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<Microsoft.Extensions.Options.IOptions<AuthenticationSettings>, IHostEnvironment, DevTokenService>(
                (options, auth, env, dev) =>
                {
                    options.MapInboundClaims = false;
                    options.Audience = auth.Value.Audience;
                    options.TokenValidationParameters.ValidateAudience = true;
                    options.TokenValidationParameters.ValidateLifetime = true;
                    if (env.IsDevelopment())
                    {
                        // Local use only: tokens come from the development token endpoint.
                        options.TokenValidationParameters.ValidateIssuer = true;
                        options.TokenValidationParameters.ValidIssuer = auth.Value.Authority;
                        options.TokenValidationParameters.IssuerSigningKey = dev.Key;
                    }
                    else
                    {
                        options.Authority = auth.Value.Authority;
                    }
                });

        var authorization = services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        foreach (var permission in Permissions.All)
        {
            authorization.AddPolicy(permission, policy => policy.RequireClaim(Permissions.ClaimType, permission));
        }
    }

    private static void AddRateLimiting(IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<RateLimitSettings>>((options, settings) =>
            {
                var limits = settings.Value;
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = limits.Permits,
                            Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                        }));
                options.OnRejected = async (context, cancellationToken) =>
                {
                    var http = context.HttpContext;
                    http.Response.Headers.RetryAfter = limits.WindowSeconds.ToString(CultureInfo.InvariantCulture);
                    var problem = http.RequestServices.GetRequiredService<IProblemDetailsService>();
                    await problem.TryWriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = http,
                        ProblemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Too many requests",
                        },
                    });
                    _ = cancellationToken;
                };
            });
    }

    private static void AddCors(IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<CorsSettings>>((options, settings) =>
                options.AddPolicy("Default", policy =>
                    policy.WithOrigins(settings.Value.AllowedOrigins).AllowAnyHeader().AllowAnyMethod()));
    }

    private static void AddLimitsAndShutdown(IServiceCollection services)
    {
        services.AddRequestTimeouts();
        services.AddOptions<Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<LimitsSettings>>((options, limits) =>
                options.DefaultPolicy = new Microsoft.AspNetCore.Http.Timeouts.RequestTimeoutPolicy
                {
                    Timeout = TimeSpan.FromSeconds(limits.Value.TimeoutSeconds),
                });
        services.AddOptions<KestrelServerOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<LimitsSettings>>((options, limits) =>
                options.Limits.MaxRequestBodySize = limits.Value.MaxBodyBytes);
        services.AddOptions<HostOptions>()
            .Configure<Microsoft.Extensions.Options.IOptions<ShutdownSettings>>((options, shutdown) =>
                options.ShutdownTimeout = TimeSpan.FromSeconds(shutdown.Value.TimeoutSeconds));
    }

    private static void AddTelemetry(IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("Acme.Orders.Api"))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddEntityFrameworkCoreInstrumentation())
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation());

        // The exporter is set by configuration: OTEL_EXPORTER_OTLP_ENDPOINT turns the OTLP exporter on.
        services.ConfigureOpenTelemetryTracerProvider((sp, tracing) =>
        {
            if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                tracing.AddOtlpExporter();
            }
        });
        services.ConfigureOpenTelemetryMeterProvider((sp, metrics) =>
        {
            if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                metrics.AddOtlpExporter();
            }
        });
    }
}
