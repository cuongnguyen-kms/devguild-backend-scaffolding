using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace Acme.Orders.Api.Logging;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddApiLogging(this WebApplicationBuilder builder)
    {
        builder.Host.UseSerilog((ctx, services, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", LogEventLevel.Fatal)
            .Enrich.FromLogContext()
            .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
            .Enrich.WithProperty("environment", ctx.HostingEnvironment.EnvironmentName)
            .Enrich.WithProperty("version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Console(ctx.HostingEnvironment.IsDevelopment()
                ? new MessageTemplateTextFormatter("{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
                : new JsonLogFormatter()));
        return builder;
    }
}
