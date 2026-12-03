using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Acme.Orders.Api.Middleware;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

namespace Acme.Orders.Api.Logging;

internal sealed class JsonLogFormatter : ITextFormatter
{
    private static readonly string[] StandardFields = ["correlationId", "traceId", "userId", "environment", "version"];

    public void Format(LogEvent logEvent, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(output);
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteString("timestamp", logEvent.Timestamp.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
            writer.WriteString("level", logEvent.Level.ToString());
            writer.WriteString("message", logEvent.RenderMessage(CultureInfo.InvariantCulture));
            foreach (var field in StandardFields)
            {
                if (logEvent.Properties.TryGetValue(field, out var v))
                {
                    writer.WriteString(field, v is ScalarValue { Value: string s } ? s : v.ToString().Trim('"'));
                }
                else
                {
                    writer.WriteNull(field);
                }
            }

            if (logEvent.Exception is not null)
            {
                writer.WriteString("exception", logEvent.Exception.ToString());
            }

            writer.WriteEndObject();
        }

        output.WriteLine(Encoding.UTF8.GetString(stream.ToArray()));
    }
}

internal sealed class RequestContextEnricher(IHttpContextAccessor? accessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);
        var http = accessor?.HttpContext;
        Add(logEvent, propertyFactory, "correlationId", http?.Items[CorrelationMiddleware.Header] as string);
        Add(logEvent, propertyFactory, "traceId", Activity.Current?.TraceId.ToString());
        Add(logEvent, propertyFactory, "userId", http?.User.FindFirst("sub")?.Value);
    }

    private static void Add(LogEvent logEvent, ILogEventPropertyFactory factory, string name, string? value)
    {
        if (value is not null)
        {
            logEvent.AddPropertyIfAbsent(factory.CreateProperty(name, value));
        }
    }
}

internal sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly string[] SensitiveNames =
        ["password", "secret", "token", "authorization", "apikey", "email", "phone", "cardnumber", "iban"];

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);
        var type = value.GetType();
        if (type.Namespace is null || !type.Namespace.StartsWith("Acme.Orders.", StringComparison.Ordinal))
        {
            result = null;
            return false;
        }

        var properties = type.GetProperties()
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .Select(p => new LogEventProperty(
                p.Name,
                SensitiveNames.Any(s => p.Name.Contains(s, StringComparison.OrdinalIgnoreCase))
                    ? new ScalarValue("***")
                    : propertyValueFactory.CreatePropertyValue(p.GetValue(value), destructureObjects: true)));
        result = new StructureValue(properties, type.Name);
        return true;
    }
}

public static class LoggingSetup
{
    public static IHostBuilder UseApiLogging(this IHostBuilder host)
    {
        ArgumentNullException.ThrowIfNull(host);
        return host.UseSerilog((ctx, services, cfg) => cfg
            .ReadFrom.Configuration(ctx.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
            .Enrich.WithProperty("environment", ctx.HostingEnvironment.EnvironmentName)
            .Enrich.WithProperty("version", typeof(Program).Assembly.GetName().Version?.ToString() ?? "unknown")
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Console(ctx.HostingEnvironment.IsDevelopment()
                ? new MessageTemplateTextFormatter("{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}")
                : new JsonLogFormatter()));
    }
}
