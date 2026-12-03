using System.Globalization;
using System.Text.Json;
using Acme.Orders.Api.Logging;
using Acme.Orders.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests.Pipeline;

public sealed class LoggingTests
{
    private static readonly string[] EightFields =
        ["timestamp", "level", "message", "correlationId", "traceId", "userId", "environment", "version"];

    [Fact]
    public void Json_log_line_holds_exactly_the_eight_standard_fields()
    {
        var output = new StringWriter();
        var context = new DefaultHttpContext();
        context.Items[CorrelationMiddleware.Header] = "corr-1";
        var accessor = new HttpContextAccessor { HttpContext = context };
        using var logger = new LoggerConfiguration()
            .Enrich.With(new RequestContextEnricher(accessor))
            .Enrich.WithProperty("environment", "Production")
            .Enrich.WithProperty("version", "1.0.0")
            .WriteTo.Sink(new DelegateSink(e => new JsonLogFormatter().Format(e, output)))
            .CreateLogger();

        logger.Information("Order {OrderId} created", 42);

        using var line = JsonDocument.Parse(output.ToString());
        var names = line.RootElement.EnumerateObject().Select(p => p.Name).ToArray();
        Assert.Equal(EightFields.Order(), names.Order());
        Assert.Equal("Order 42 created", line.RootElement.GetProperty("message").GetString());
        Assert.Equal("corr-1", line.RootElement.GetProperty("correlationId").GetString());
        Assert.Equal(JsonValueKind.Null, line.RootElement.GetProperty("userId").ValueKind);
        Assert.Equal("Production", line.RootElement.GetProperty("environment").GetString());
    }

    [Fact]
    public async Task Correlation_id_is_put_in_the_log_scope_of_the_request()
    {
        var logger = new CapturingLogger<CorrelationMiddleware>();
        var middleware = new CorrelationMiddleware(_ => Task.CompletedTask, logger);
        var context = new DefaultHttpContext();
        context.Request.Headers[CorrelationMiddleware.Header] = "corr-2";

        await middleware.InvokeAsync(context);

        var scope = Assert.IsType<Dictionary<string, object>>(Assert.Single(logger.Scopes));
        Assert.Equal("corr-2", scope["correlationId"]);
    }

    [Fact]
    public void Object_with_an_email_address_is_masked_in_the_log_output()
    {
        var output = new StringWriter();
        using var logger = new LoggerConfiguration()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Sink(new DelegateSink(e => output.Write(e.RenderMessage(CultureInfo.InvariantCulture))))
            .CreateLogger();

        logger.Information("Customer {@Customer}", new Customer("Ada", "ada@example.com", "s3cret"));

        var text = output.ToString();
        Assert.Contains("***", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ada@example.com", text, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", text, StringComparison.Ordinal);
        Assert.Contains("Ada", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Outbound_calls_carry_the_correlation_id_of_the_current_request()
    {
        var context = new DefaultHttpContext();
        context.Items[CorrelationMiddleware.Header] = "corr-3";
        var recorder = new RecordingHandler();
        var handler = new OutboundCorrelationHandler(new HttpContextAccessor { HttpContext = context }) { InnerHandler = recorder };
        using var client = new HttpClient(handler);

        await client.GetAsync(new Uri("https://reference.example.com/status"));

        Assert.Equal("corr-3", recorder.Request!.Headers.GetValues(CorrelationMiddleware.Header).Single());
    }

    private sealed record Customer(string Name, string Email, string Password);

    private sealed class DelegateSink(Action<LogEvent> write) : ILogEventSink
    {
        public void Emit(LogEvent logEvent) => write(logEvent);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK));
        }
    }
}
