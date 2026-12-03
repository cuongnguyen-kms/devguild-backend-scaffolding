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
        ArgumentNullException.ThrowIfNull(services);

        AddSettings(services);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<ICorrelationContext, HttpCorrelationContext>();
        services.AddHealthChecks();
        AddErrorHandling(services);
        AddLimits(services);
        AddVersioningAndDocumentation(services);
        AddSecurity(services);
        AddTelemetry(services);

        services.AddOptions<HostOptions>()
            .Configure<IOptions<ShutdownSettings>>((options, shutdown) =>
                options.ShutdownTimeout = TimeSpan.FromSeconds(shutdown.Value.TimeoutSeconds));
        return services;
    }

    private static void AddSettings(IServiceCollection services)
    {
        services.AddOptions<AuthenticationSettings>().BindConfiguration(AuthenticationSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<LimitsSettings>().BindConfiguration(LimitsSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<RateLimitSettings>().BindConfiguration(RateLimitSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<CorsSettings>().BindConfiguration(CorsSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<DocumentationSettings>().BindConfiguration(DocumentationSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ShutdownSettings>().BindConfiguration(ShutdownSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<SecretsSettings>().BindConfiguration(SecretsSettings.SectionName).ValidateDataAnnotations().ValidateOnStart();
    }

    private static void AddErrorHandling(IServiceCollection services)
    {
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions["traceId"] = Activity.Current?.TraceId.ToString() ?? context.HttpContext.TraceIdentifier;
                context.ProblemDetails.Extensions["correlationId"] = context.HttpContext.Items[CorrelationMiddleware.Header];
            });
    }

    private static void AddLimits(IServiceCollection services)
    {
        services.AddOptions<KestrelServerOptions>()
            .Configure<IOptions<LimitsSettings>>((options, limits) => options.Limits.MaxRequestBodySize = limits.Value.MaxBodyBytes);
        services.AddRequestTimeouts();
        services.AddOptions<RequestTimeoutOptions>()
            .Configure<IOptions<LimitsSettings>>((options, limits) =>
                options.DefaultPolicy = new RequestTimeoutPolicy { Timeout = TimeSpan.FromSeconds(limits.Value.TimeoutSeconds) });

        services.AddRateLimiter(_ => { });
        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitSettings>>((options, settings) =>
            {
                var limits = settings.Value;
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                    context.Request.Path.StartsWithSegments("/health")
                        ? RateLimitPartition.GetNoLimiter("health")
                        : RateLimitPartition.GetFixedWindowLimiter(
                            context.User.FindFirst("sub")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                            _ => new FixedWindowRateLimiterOptions
                            {
                                PermitLimit = limits.Permits,
                                Window = TimeSpan.FromSeconds(limits.WindowSeconds),
                            }));
                options.OnRejected = async (context, _) =>
                {
                    var http = context.HttpContext;
                    http.Response.Headers.RetryAfter = limits.WindowSeconds.ToString(CultureInfo.InvariantCulture);
                    await http.RequestServices.GetRequiredService<IProblemDetailsService>().TryWriteAsync(new ProblemDetailsContext
                    {
                        HttpContext = http,
                        ProblemDetails = new ProblemDetails { Status = StatusCodes.Status429TooManyRequests, Title = "Too many requests" },
                    });
                };
            });

        services.AddCors();
        services.AddOptions<CorsOptions>()
            .Configure<IOptions<CorsSettings>>((options, cors) =>
                options.AddPolicy("Default", policy => policy.WithOrigins(cors.Value.AllowedOrigins).AllowAnyHeader().AllowAnyMethod()));
    }

    private static void AddVersioningAndDocumentation(IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1, 0);
            options.AssumeDefaultVersionWhenUnspecified = false;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        }).AddApiExplorer(options => options.GroupNameFormat = "'v'V");

        services.AddOpenApi("v1", options => options.AddDocumentTransformer((document, _, _) =>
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
            .Configure<IOptions<AuthenticationSettings>, IHostEnvironment, DevTokenService>((options, auth, env, dev) =>
            {
                options.MapInboundClaims = false;
                options.Audience = auth.Value.Audience;
                options.TokenValidationParameters.ValidateAudience = true;
                options.TokenValidationParameters.ValidateLifetime = true;
                if (env.IsDevelopment())
                {
                    options.TokenValidationParameters.ValidateIssuer = true;
                    options.TokenValidationParameters.ValidIssuer = auth.Value.Authority;
                    options.TokenValidationParameters.IssuerSigningKey = dev.Key;
                }
                else
                {
                    options.Authority = auth.Value.Authority;
                }
            });

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Permissions.ProductsRead, policy => policy.RequireClaim("permission", Permissions.ProductsRead))
            .AddPolicy(Permissions.ProductsWrite, policy => policy.RequireClaim("permission", Permissions.ProductsWrite))
            .AddPolicy(Permissions.ProductsDelete, policy => policy.RequireClaim("permission", Permissions.ProductsDelete));
    }

    private static void AddTelemetry(IServiceCollection services)
    {
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("Acme.Orders.Api"))
            .WithTracing(tracing => tracing.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddEntityFrameworkCoreInstrumentation())
            .WithMetrics(metrics => metrics.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation());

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
