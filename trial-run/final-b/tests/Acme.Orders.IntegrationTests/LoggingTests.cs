using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Api.Http;
using Acme.Orders.IntegrationTests.Support;
using Serilog;
using Serilog.Events;
using Xunit.Abstractions;

namespace Acme.Orders.IntegrationTests;

public sealed class LoggingTests(ApiFactory factory, ITestOutputHelper output) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Correlation_id_from_the_request_is_in_the_response_header_and_in_the_log_entries()
    {
        using var client = await TestClient.CreateAsync(factory);
        const string id = "test-correlation-123";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/products")
        {
            Content = JsonContent.Create(new { sku = "", name = "", price = -1 }),
        };
        request.Headers.Add(CorrelationMiddleware.Header, id);

        var response = await client.SendAsync(request);

        Assert.Equal(id, response.Headers.GetValues(CorrelationMiddleware.Header).Single());
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(
            factory.Sink.Events,
            e => e.Properties.TryGetValue("correlationId", out var value) && value.ToString().Trim('"') == id);
    }

    [Fact]
    public async Task Generated_correlation_id_is_returned_when_the_request_has_none()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.False(string.IsNullOrEmpty(response.Headers.GetValues(CorrelationMiddleware.Header).Single()));
    }

    [Fact]
    public void Logged_object_with_an_email_address_shows_a_mask()
    {
        var events = new List<LogEvent>();
        using var logger = new LoggerConfiguration()
            .Destructure.With(new Api.Logging.SensitiveDataDestructuringPolicy())
            .WriteTo.Sink(new DelegateSink(events.Add))
            .CreateLogger();

        logger.Information("Customer {@Customer}", new CustomerPayload("Ada", "ada@example.com", "s3cret", "+1 555 0100"));

        var rendered = events.Single().RenderMessage(CultureInfo.InvariantCulture);
        Assert.Contains("***", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", rendered, StringComparison.Ordinal);
        Assert.DoesNotContain("555", rendered, StringComparison.Ordinal);
        Assert.Contains("Ada", rendered, StringComparison.Ordinal);
    }

    [Fact]
    public void Json_formatter_writes_the_eight_standard_fields()
    {
        var events = new List<LogEvent>();
        using var logger = new LoggerConfiguration()
            .Enrich.WithProperty("environment", "Production")
            .Enrich.WithProperty("version", "1.0.0.0")
            .Enrich.WithProperty("correlationId", "c-1")
            .Enrich.WithProperty("traceId", "t-1")
            .Enrich.WithProperty("userId", "user-1")
            .WriteTo.Sink(new DelegateSink(events.Add))
            .CreateLogger();
        logger.Information("Product {ProductId} created", 190);

        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        new Api.Logging.JsonLogFormatter().Format(events.Single(), writer);

        output.WriteLine(writer.ToString());
        using var json = JsonDocument.Parse(writer.ToString());
        foreach (var field in new[] { "timestamp", "level", "message", "correlationId", "traceId", "userId", "environment", "version" })
        {
            Assert.True(json.RootElement.TryGetProperty(field, out _), field);
        }

        Assert.Equal("Product 190 created", json.RootElement.GetProperty("message").GetString());
        Assert.Equal("c-1", json.RootElement.GetProperty("correlationId").GetString());
    }

    private sealed record CustomerPayload(string Name, string Email, string Password, string Phone);

    private sealed class DelegateSink(Action<LogEvent> write) : Serilog.Core.ILogEventSink
    {
        public void Emit(LogEvent logEvent) => write(logEvent);
    }
}
