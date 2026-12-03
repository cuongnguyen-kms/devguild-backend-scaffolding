using Acme.Orders.Api.Logging;
using Acme.Orders.IntegrationTests.Support;
using Serilog;

namespace Acme.Orders.IntegrationTests;

public sealed class LoggingTests
{
    public sealed record Customer(string Name, string Email, string Password);

    [Fact]
    public void Sensitive_properties_are_masked_in_log_output()
    {
        var sink = new CollectingSink();
        using var logger = new LoggerConfiguration()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("Customer created {@Customer}", new Customer("Ada", "ada@example.com", "hunter2"));

        var rendered = sink.Events.Single().RenderMessage(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Contains("Email: \"***\"", rendered, StringComparison.Ordinal);
        Assert.Contains("Password: \"***\"", rendered, StringComparison.Ordinal);
        Assert.Contains("Name: \"Ada\"", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("hunter2", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void Json_log_line_has_the_eight_standard_fields()
    {
        var formatter = new JsonLogFormatter();
        var events = new CollectingSink();
        using var logger = new LoggerConfiguration()
            .Enrich.WithProperty("environment", "Production")
            .Enrich.WithProperty("version", "1.0.0.0")
            .Enrich.WithProperty("correlationId", "c-1")
            .WriteTo.Sink(events)
            .CreateLogger();

        logger.Information("Hello {Name}", "world");
        using var writer = new StringWriter();
        formatter.Format(events.Events.Single(), writer);

        using var json = System.Text.Json.JsonDocument.Parse(writer.ToString());
        foreach (var field in new[] { "timestamp", "level", "message", "correlationId", "traceId", "userId", "environment", "version" })
        {
            Assert.True(json.RootElement.TryGetProperty(field, out _), field);
        }
    }
}
