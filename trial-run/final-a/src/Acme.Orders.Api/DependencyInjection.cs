using System.Diagnostics;
using System.Globalization;
using System.Threading.RateLimiting;
using Acme.Orders.Api.Auth;
using Acme.Orders.Api.Http;
using Acme.Orders.Api.Settings;
using Acme.Orders.Application.Common;
using Asp.Versioning;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Acme.Orders.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services)
    {
        AddSettings(services);
        AddRequestPipelineServices(services);
        AddVersioningAndDocumentation(services);
        AddSecurity(services);
        AddObservability(services);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddSingleton<ICorrelationContext, HttpCorrelationContext>();
        services.AddHealthChecks();
        return services;
    }

    private static void AddSettings(IServiceCollection services)
    {
        services.AddOptions<ShutdownSettings>()
            .BindConfiguration(ShutdownSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<SecretsSettings>()
            .BindConfiguration(SecretsSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<AuthenticationSettings>()
            .BindConfiguration(AuthenticationSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<LimitsSettings>()
            .BindConfiguration(LimitsSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<RateLimitSettings>()
            .BindConfiguration(RateLimitSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<CorsSettings>()
            .BindConfiguration(CorsSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<DocumentationSettings>()
            .BindConfiguration(DocumentationSettings.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddOptions<HostOptions>()
            .Configure<IOptions<ShutdownSettings>>((options, shutdown) =>
                options.ShutdownTimeout = TimeSpan.FromSeconds(shutdown.Value.TimeoutSeconds));
    }

    private static void AddRequestPipelineServices(IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = ctx =>
            {
                ctx.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? ctx.HttpContext.TraceIdentifier;
                ctx.ProblemDetails.Extensions["correlationId"] = ctx.HttpContext.Items[CorrelationMiddleware.Header];
            });
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddOptions<KestrelServerOptions>()
            .Configure<IOptions<LimitsSettings>>((o, limits) => o.Limits.MaxRequestBodySize = limits.Value.MaxBodyBytes);
        services.AddRequestTimeouts();
        services.AddOptions<RequestTimeoutOptions>()
            .Configure<IOptions<LimitsSettings>>((o, limits) =>
                o.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(limits.Value.TimeoutSeconds) });

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsSettings>>((o, cors) =>
                o.AddPolicy("Default", p => p
                    .WithOrigins(cors.Value.AllowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .WithExposedHeaders("Location", "ETag", CorrelationMiddleware.Header, "Idempotent-Replayed")));

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitSettings>>((o, settings) =>
            {
                var limits = settings.Value;
                o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                    ctx.Request.Path.StartsWithSegments("/health", StringComparison.Ordinal)
                        ? RateLimitPartition.GetNoLimiter("health")
                        : RateLimitPartition.GetFixedWindowLimiter(
                            ctx.User.FindFirst("sub")?.Value ?? ctx.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = limits.Permits,
                                Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                            }));
                o.OnRejected = async (ctx, _) =>
                {
                    var http = ctx.HttpContext;
                    http.Response.Headers.RetryAfter = limits.WindowSeconds.ToString(CultureInfo.InvariantCulture);
                    http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = http,
                        ProblemDetails = new ProblemDetails
                        {
                            Status = StatusCodes.Status429TooManyRequests,
                            Title = "Too many requests",
                        },
                    });
                };
            });
    }

    private static void AddVersioningAndDocumentation(IServiceCollection services)
    {
        services.AddApiVersioning(o =>
        {
            o.DefaultApiVersion = new ApiVersion(1, 0);
            o.AssumeDefaultVersionWhenUnspecified = false;
            o.ReportApiVersions = true;
            o.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddApiExplorer(o => o.GroupNameFormat = "'v'V");

        services.AddOpenApi("v1", o => o.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
            {
                ["Bearer"] = new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" },
            };
            document.Security = [new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference("Bearer", document)] = [] }];

            // The URL segment holds the version. Publish /api/v1/... and drop the version parameter.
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
            .Configure<IOptions<AuthenticationSettings>, IHostEnvironment, DevTokenService>((o, auth, env, dev) =>
            {
                o.MapInboundClaims = false;
                o.Audience = auth.Value.Audience;
                o.TokenValidationParameters.ValidateAudience = true;
                o.TokenValidationParameters.ValidateLifetime = true;
                if (env.IsDevelopment())
                {
                    o.TokenValidationParameters.ValidateIssuer = true;
                    o.TokenValidationParameters.ValidIssuer = auth.Value.Authority;
                    o.TokenValidationParameters.IssuerSigningKey = dev.Key;
                }
                else
                {
                    o.Authority = auth.Value.Authority;
                }
            });

        var authorization = services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
        foreach (var permission in Permissions.All)
        {
            authorization.AddPolicy(permission, p => p.RequireClaim("permission", permission));
        }
    }

    private static void AddObservability(IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService("Acme.Orders.Api"))
            .WithTracing(t => t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddEntityFrameworkCoreInstrumentation())
            .WithMetrics(m => m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation());

        services.ConfigureOpenTelemetryTracerProvider((sp, t) =>
        {
            if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                t.AddOtlpExporter();
            }
        });
        services.ConfigureOpenTelemetryMeterProvider((sp, m) =>
        {
            if (!string.IsNullOrWhiteSpace(sp.GetRequiredService<IConfiguration>()["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                m.AddOtlpExporter();
            }
        });
    }
}
