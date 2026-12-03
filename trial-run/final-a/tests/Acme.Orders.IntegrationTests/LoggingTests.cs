using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Acme.Orders.Api.Logging;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests;

public class LoggingTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Correlation_id_sent_by_the_caller_is_returned_and_written_to_the_log_entries()
    {
        var sink = new CollectingSink();
        using var host = WithFailingService(sink, new NotFoundException("missing"));
        using var client = await host.CreateAuthenticatedClientAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));
        request.Headers.Add("X-Correlation-ID", "corr-log-1");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("corr-log-1", Assert.Single(response.Headers.GetValues("X-Correlation-ID")));
        Assert.Contains(
            sink.Events,
            e => e.Level == LogEventLevel.Warning && e.Properties.TryGetValue("correlationId", out var id) && id is ScalarValue { Value: "corr-log-1" });
    }

    [Fact]
    public async Task Unexpected_exception_returns_a_safe_500_and_writes_one_error_log_entry()
    {
        var sink = new CollectingSink();
        using var host = WithFailingService(sink, new InvalidOperationException("password=hunter2 SELECT * FROM products"));
        using var client = await host.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
        Assert.DoesNotContain("SELECT", body, StringComparison.Ordinal);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("An unexpected error occurred.", json.RootElement.GetProperty("detail").GetString());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
        var error = Assert.Single(sink.Events, e => e.Level >= LogEventLevel.Error);
        Assert.NotNull(error.Exception);
    }

    [Fact]
    public void Sensitive_properties_are_masked_when_an_object_is_logged()
    {
        var sink = new CollectingSink();
        using var logger = new LoggerConfiguration()
            .Destructure.With<SensitiveDataDestructuringPolicy>()
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger.Information("Customer created {@Customer}", new Customer("Ann", "ann@example.com", "s3cret"));

        var message = Assert.Single(sink.Events).RenderMessage(CultureInfo.InvariantCulture);
        Assert.Contains("***", message, StringComparison.Ordinal);
        Assert.Contains("Ann", message, StringComparison.Ordinal);
        Assert.DoesNotContain("ann@example.com", message, StringComparison.Ordinal);
        Assert.DoesNotContain("s3cret", message, StringComparison.Ordinal);
    }

    [Fact]
    public void Json_log_line_holds_the_eight_standard_fields()
    {
        var sink = new CollectingSink();
        using var logger = new LoggerConfiguration()
            .Enrich.WithProperty("environment", "Production")
            .Enrich.WithProperty("version", "1.0.0.0")
            .WriteTo.Sink(sink)
            .CreateLogger();

        logger
            .ForContext("correlationId", "c-7f3a")
            .ForContext("traceId", "4bf92f3577b34da6a3ce929d0e0e4736")
            .ForContext("userId", "dev-user")
            .Information("Product {ProductId} created", "0190a1");
        using var writer = new StringWriter();
        new JsonLogFormatter().Format(Assert.Single(sink.Events), writer);

        using var json = JsonDocument.Parse(writer.ToString());
        var names = json.RootElement.EnumerateObject().Select(p => p.Name).ToList();
        Assert.Equal(
            ["timestamp", "level", "message", "correlationId", "traceId", "userId", "environment", "version"],
            names);
        Assert.Equal("c-7f3a", json.RootElement.GetProperty("correlationId").GetString());
        Assert.Equal("Information", json.RootElement.GetProperty("level").GetString());
    }

    [Fact]
    public void Json_log_line_writes_null_for_a_field_the_event_does_not_have()
    {
        var sink = new CollectingSink();
        using var logger = new LoggerConfiguration().WriteTo.Sink(sink).CreateLogger();

        logger.Warning("Plain message");
        using var writer = new StringWriter();
        new JsonLogFormatter().Format(Assert.Single(sink.Events), writer);

        using var json = JsonDocument.Parse(writer.ToString());
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("correlationId").ValueKind);
        Assert.Equal(JsonValueKind.Null, json.RootElement.GetProperty("userId").ValueKind);
    }

    private Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> WithFailingService(CollectingSink sink, Exception exception) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(services =>
        {
            services.AddSingleton<ILogEventSink>(sink);
            services.AddScoped<IProductService>(_ => new FailingProductService(exception));
        }));

    internal sealed class CollectingSink : ILogEventSink
    {
        private readonly ConcurrentQueue<LogEvent> _events = new();

        public IReadOnlyCollection<LogEvent> Events => _events;

        public void Emit(LogEvent logEvent) => _events.Enqueue(logEvent);
    }

    private sealed record Customer(string Name, string Email, string Password);

    private sealed class FailingProductService(Exception exception) : IProductService
    {
        public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken) => throw exception;

        public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) => throw exception;

        public Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken) => throw exception;

        public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken) => throw exception;

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw exception;
    }
}
