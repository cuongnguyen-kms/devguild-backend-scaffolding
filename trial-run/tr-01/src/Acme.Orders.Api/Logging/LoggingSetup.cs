using System.Diagnostics;
using System.Text.Json;
using Acme.Orders.Api.Middleware;
using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

namespace Acme.Orders.Api.Logging;

/// <summary>Configures the logging provider (O01 = Serilog) once, at startup.</summary>
public static class LoggingSetup
{
    private const string DevelopmentTemplate = "{Timestamp:HH:mm:ss} {Level:u3} {Message:lj}{NewLine}{Exception}";

    public static void Configure(HostBuilderContext context, IServiceProvider services, LoggerConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var version = typeof(LoggingSetup).Assembly.GetName().Version?.ToString() ?? "unknown";
        var environment = context.HostingEnvironment.EnvironmentName;
        configuration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.With(new RequestContextEnricher(services.GetService<IHttpContextAccessor>()))
            .Enrich.WithProperty("environment", environment)
            .Enrich.WithProperty("version", version)
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Console(
                context.HostingEnvironment.IsDevelopment()
                    ? new MessageTemplateTextFormatter(DevelopmentTemplate)
                    : new JsonLogFormatter());
    }
}

/// <summary>Adds correlationId, traceId and userId to every log event.</summary>
internal sealed class RequestContextEnricher(IHttpContextAccessor? accessor) : ILogEventEnricher
{
    public void Enrich(LogEvent logEvent, ILogEventPropertyFactory propertyFactory)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(propertyFactory);
        var http = accessor?.HttpContext;
        var traceId = Activity.Current?.TraceId.ToString();
        var correlationId = http?.Items[CorrelationMiddleware.Header] as string;
        var userId = http?.User.FindFirst("sub")?.Value;
        if (correlationId is not null)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("correlationId", correlationId));
        }

        if (traceId is not null)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("traceId", traceId));
        }

        if (userId is not null)
        {
            logEvent.AddPropertyIfAbsent(propertyFactory.CreateProperty("userId", userId));
        }
    }
}

/// <summary>Masks passwords, tokens and personal data fields of application types in logs (SEC-05).</summary>
internal sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private const string Mask = "***";

    private static readonly string[] SensitiveNames =
    [
        "password", "secret", "token", "authorization", "apikey", "email", "phone", "cardnumber", "iban",
    ];

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out LogEventPropertyValue? result)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(propertyValueFactory);
        var type = value.GetType();
        if (type.Namespace is null || !type.Namespace.StartsWith("Acme.", StringComparison.Ordinal))
        {
            result = null;
            return false;
        }

        var properties = type.GetProperties()
            .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
            .Select(p => new LogEventProperty(
                p.Name,
                IsSensitive(p.Name)
                    ? new ScalarValue(Mask)
                    : propertyValueFactory.CreatePropertyValue(p.GetValue(value), destructureObjects: true)));
        result = new StructureValue(properties, type.Name);
        return true;
    }

    private static bool IsSensitive(string name) =>
        SensitiveNames.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase));
}

/// <summary>JSON log line with the standard fields: timestamp, level, message, correlationId, traceId, userId, environment, version.</summary>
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
            writer.WriteString("timestamp", logEvent.Timestamp.UtcDateTime.ToString("O", System.Globalization.CultureInfo.InvariantCulture));
            writer.WriteString("level", logEvent.Level.ToString());
            writer.WriteString("message", logEvent.RenderMessage(System.Globalization.CultureInfo.InvariantCulture));
            foreach (var field in StandardFields)
            {
                if (logEvent.Properties.TryGetValue(field, out var value))
                {
                    writer.WriteString(field, Plain(value));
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

        output.WriteLine(System.Text.Encoding.UTF8.GetString(stream.ToArray()));
    }

    private static string Plain(LogEventPropertyValue value) =>
        value is ScalarValue { Value: string text } ? text : value.ToString().Trim('"');
}
