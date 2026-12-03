using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests;

public sealed class PipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    private static void AssertProblemShape(JsonElement body, int status)
    {
        Assert.Equal(status, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task Unknown_route_returns_404_problem_details_with_trace_and_correlation_ids()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.GetAsync("/api/v1/unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertProblemShape(await ReadJsonAsync(response), 404);
    }

    [Fact]
    public async Task Unknown_route_without_a_token_is_rejected_with_problem_details()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/unknown");

        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound);
        AssertProblemShape(await ReadJsonAsync(response), (int)response.StatusCode);
    }

    [Fact]
    public async Task Versioned_response_reports_supported_versions()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/products", new { sku = "", name = "", price = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("1.0", response.Headers.GetValues("api-supported-versions").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Validation_failure_returns_400_with_field_errors()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.PostAsJsonAsync("/api/v1/products", new { sku = "", name = "", price = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJsonAsync(response);
        AssertProblemShape(body, 400);
        var errors = body.GetProperty("errors");
        Assert.True(errors.TryGetProperty("sku", out _));
        Assert.True(errors.TryGetProperty("name", out _));
        Assert.True(errors.TryGetProperty("price", out _));
    }

    [Fact]
    public async Task Wrong_method_returns_405_problem_details_with_allow_header()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.PatchAsync($"/api/v1/products/{Guid.NewGuid()}", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.True(response.Content.Headers.Allow.Count > 0);
        AssertProblemShape(await ReadJsonAsync(response), 405);
    }

    [Fact]
    public async Task Unsupported_media_type_returns_415_problem_details()
    {
        using var client = await TestClient.CreateAsync(factory);
        using var content = new StringContent("plain text", Encoding.UTF8, "text/plain");

        var response = await client.PostAsync("/api/v1/products", content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        AssertProblemShape(await ReadJsonAsync(response), 415);
    }

    [Fact]
    public async Task Oversized_body_returns_413_problem_details()
    {
        using var client = await TestClient.CreateAsync(factory);
        using var content = new ByteArrayContent(new byte[2 * 1024 * 1024]);
        content.Headers.ContentType = new("application/json");

        var response = await client.PostAsync("/api/v1/products", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        AssertProblemShape(await ReadJsonAsync(response), 413);
    }

    [Fact]
    public async Task Authenticated_response_carries_security_headers()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.GetAsync("/api/v1/unknown");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Request_over_the_rate_limit_returns_429_with_retry_after()
    {
        using var limited = factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimit:Permits", "3"));
        using var client = await TestClient.CreateAsync(limited, subject: "rate-user");

        HttpResponseMessage? last = null;
        for (var i = 0; i < 6; i++)
        {
            last = await client.GetAsync("/api/v1/unknown");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        Assert.True(last.Headers.Contains("Retry-After"));
        AssertProblemShape(await ReadJsonAsync(last), 429);
    }

    [Fact]
    public async Task Health_endpoints_are_never_rate_limited()
    {
        using var limited = factory.WithWebHostBuilder(builder => builder.UseSetting("RateLimit:Permits", "1"));
        using var client = limited.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            var response = await client.GetAsync("/health/live");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task Request_from_an_unlisted_origin_gets_no_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://evil.example.com");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Request_from_a_listed_origin_gets_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://app.example.com");

        var response = await client.SendAsync(request);

        Assert.Equal("https://app.example.com", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Unexpected_exception_returns_a_safe_500_and_writes_one_error_log_entry()
    {
        using var throwing = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddScoped<IProductService, ThrowingProductService>()));
        using var client = await TestClient.CreateAsync(throwing);

        var response = await client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret internal detail", text, StringComparison.Ordinal);
        Assert.DoesNotContain("ThrowingProductService", text, StringComparison.Ordinal);
        AssertProblemShape(JsonDocument.Parse(text).RootElement, 500);

        var errors = factory.Sink.Events.Where(e => e.Level == LogEventLevel.Error).ToList();
        Assert.Single(errors);
    }

    private sealed class ThrowingProductService : IProductService
    {
        public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken) => throw Failure();

        public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) => throw Failure();

        public Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken) => throw Failure();

        public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken) => throw Failure();

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw Failure();

        private static InvalidOperationException Failure() => new("secret internal detail");
    }
}
