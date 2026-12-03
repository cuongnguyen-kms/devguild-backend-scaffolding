using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Acme.Orders.Api.Http;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting;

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

    private static void Add(LogEvent e, ILogEventPropertyFactory f, string name, string? value)
    {
        if (value is not null)
        {
            e.AddPropertyIfAbsent(f.CreateProperty(name, value));
        }
    }
}

internal sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly string[] SensitiveNames =
        ["password", "secret", "token", "authorization", "apikey", "email", "phone", "cardnumber", "iban"];

    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out LogEventPropertyValue? result)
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

internal static partial class StartupLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Starting {Application} {Version} in {Environment}")]
    public static partial void Starting(this ILogger logger, string application, string version, string environment);
}
