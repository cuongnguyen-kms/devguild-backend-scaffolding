using System.Globalization;
using System.Text;
using System.Text.Json;
using Serilog.Events;
using Serilog.Formatting;

namespace Acme.Orders.Api.Logging;

/// <summary>Writes one JSON object per log event with exactly the eight standard fields (OBS-03).</summary>
public sealed class JsonLogFormatter : ITextFormatter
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
                if (logEvent.Properties.TryGetValue(field, out var value))
                {
                    writer.WriteString(field, value is ScalarValue { Value: string text } ? text : value.ToString().Trim('"'));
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
