using Serilog;
using Serilog.Events;
using Serilog.Formatting.Display;

namespace Acme.Orders.Api.Logging;

public static class LoggingExtensions
{
    public static WebApplicationBuilder AddApiLogging(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
            .Enrich.WithProperty("environment", context.HostingEnvironment.EnvironmentName)
            .Enrich.WithProperty("version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Console(context.HostingEnvironment.IsDevelopment()
                ? new MessageTemplateTextFormatter("{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
                : new JsonLogFormatter()));
        return builder;
    }
}
