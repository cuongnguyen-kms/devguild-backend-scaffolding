using System.Net;
using System.Net.Http.Headers;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests;

public sealed class PipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Liveness_returns_200_and_readiness_returns_503_when_the_database_is_down()
    {
        using var client = factory.CreateClient();

        var live = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public async Task Request_without_a_token_returns_401_in_the_error_format()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
        Assert.True(body.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Expired_token_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await client.TokenAsync("dev-user", ["products:read"], expiresInSeconds: -3600);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_for_another_audience_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await client.TokenAsync("dev-user", ["products:read"], audience: "someone-else");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Missing_permission_returns_403_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("dev-user");

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.Equal(403, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public async Task Unknown_route_returns_404_with_trace_and_correlation_ids()
    {
        using var client = await factory.AuthenticatedAsync("dev-user");

        var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
        Assert.True(body.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Wrong_method_returns_405_with_allow_header_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:read");

        var response = await client.DeleteAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.True(response.Content.Headers.Allow.Count > 0);
        using var body = await response.ReadJsonAsync();
        Assert.Equal(405, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Wrong_media_type_returns_415_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:write");
        using var content = new StringContent("sku", System.Text.Encoding.UTF8, "text/plain");

        var response = await client.PostAsync(new Uri("/api/v1/products", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.Equal(415, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Invalid_create_request_returns_400_with_an_error_for_the_failing_field()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:write");
        using var content = TestClient.Json("""{"sku":"","name":"Pen","price":2}""");

        var response = await client.PostAsync(new Uri("/api/v1/products", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("sku", out _));
        Assert.True(body.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Page_size_above_the_maximum_returns_400()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:read");

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task Unknown_sort_field_returns_400()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:read");

        var response = await client.GetAsync(new Uri("/api/v1/products?sort=unknown", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact]
    public async Task Oversized_body_returns_413_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:write");
        using var content = new ByteArrayContent(new byte[1_200_000]);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var response = await client.PostAsync(new Uri("/api/v1/products", UriKind.Relative), content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.Equal(413, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Authenticated_response_carries_the_security_headers()
    {
        using var client = await factory.AuthenticatedAsync("dev-user");

        var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Request_from_an_unlisted_origin_gets_no_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/health/live", UriKind.Relative));
        request.Headers.Add("Origin", "https://evil.example");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Request_from_a_listed_origin_gets_the_cors_header()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/health/live", UriKind.Relative));
        request.Headers.Add("Origin", "http://localhost:3000");

        var response = await client.SendAsync(request);

        Assert.Equal("http://localhost:3000", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task Correlation_id_from_the_request_is_returned_and_logged()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:write");
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/v1/products", UriKind.Relative))
        {
            Content = TestClient.Json("""{"sku":"","name":"Pen","price":2}"""),
        };
        request.Headers.Add("X-Correlation-ID", "test-correlation-42");

        var response = await client.SendAsync(request);

        Assert.Equal("test-correlation-42", response.Headers.GetValues("X-Correlation-ID").Single());
        using var body = await response.ReadJsonAsync();
        Assert.Equal("test-correlation-42", body.RootElement.GetProperty("correlationId").GetString());
        Assert.Contains(
            factory.Sink.Events,
            e => e.Properties.TryGetValue("correlationId", out var v) && v.ToString().Contains("test-correlation-42", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Swagger_ui_script_lists_the_openapi_document()
    {
        using var client = factory.CreateClient();

        var index = await client.GetAsync(new Uri("/swagger/index.html", UriKind.Relative));
        var script = await client.GetAsync(new Uri("/swagger/index.js", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Contains("/openapi/v1.json", await script.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Openapi_document_has_kebab_case_plural_paths_and_no_entity_schema()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        var paths = body.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("/api/v1/products", paths);
        Assert.Contains("/api/v1/products/{id}", paths);
        Assert.All(paths.Where(p => p.StartsWith("/api/", StringComparison.Ordinal)), p => Assert.Equal(p.ToLowerInvariant(), p));
        var schemas = body.RootElement.GetProperty("components").GetProperty("schemas").EnumerateObject().Select(s => s.Name).ToList();
        Assert.DoesNotContain("Product", schemas);
        Assert.Contains("ProductResponse", schemas);
        Assert.True(body.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    [Fact]
    public async Task Log_output_masks_sensitive_properties()
    {
        using var client = factory.CreateClient();
        var logger = factory.Services.GetRequiredService<ILogger<PipelineTests>>();

        LogCustomer(logger, new SampleCustomer("Ann", "ann@example.com"));

        var logged = factory.Sink.Events.LastOrDefault(e => e.MessageTemplate.Text.Contains("Customer", StringComparison.Ordinal));
        Assert.True(logged is not null, string.Join(" | ", factory.Sink.Events.Select(e => e.MessageTemplate.Text)));
        var rendered = logged.Properties["Customer"].ToString();
        Assert.DoesNotContain("ann@example.com", rendered, StringComparison.Ordinal);
        Assert.Contains("***", rendered, StringComparison.Ordinal);
        await Task.CompletedTask;
    }

    private static void LogCustomer(ILogger logger, SampleCustomer customer) =>
        PipelineLog.Customer(logger, customer);
}

public sealed class RateLimitTests(LowRateLimitApiFactory factory) : IClassFixture<LowRateLimitApiFactory>
{
    [Fact]
    public async Task Exceeding_the_limit_returns_429_with_retry_after_in_the_error_format()
    {
        using var client = factory.CreateClient();
        HttpResponseMessage? last = null;
        for (var i = 0; i < 3; i++)
        {
            last = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        Assert.True(last.Headers.Contains("Retry-After"));
        using var body = await last.ReadJsonAsync();
        Assert.Equal(429, body.RootElement.GetProperty("status").GetInt32());
    }
}

public sealed class FailingServiceApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(s => s.AddScoped<IProductService, FailingProductService>());
    }
}

public sealed class ErrorHandlingTests(FailingServiceApiFactory factory) : IClassFixture<FailingServiceApiFactory>
{
    [Fact]
    public async Task Thrown_exception_returns_a_safe_500_and_writes_one_error_log_entry()
    {
        using var client = await factory.AuthenticatedAsync("dev-user", "products:read");

        var response = await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secret internal detail", text, StringComparison.Ordinal);
        Assert.DoesNotContain("InvalidOperationException", text, StringComparison.Ordinal);
        Assert.Equal(1, factory.Sink.Events.Count(e => e.Level == LogEventLevel.Error));
    }
}

public sealed record SampleCustomer(string Name, string Email);

internal sealed class FailingProductService : IProductService
{
    public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken) => throw Failure();

    public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) => throw Failure();

    public Task<Acme.Orders.Application.Common.PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken) =>
        throw Failure();

    public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken) =>
        throw Failure();

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw Failure();

    private static InvalidOperationException Failure() => new("secret internal detail");
}

internal static partial class PipelineLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Customer saved {@Customer}")]
    public static partial void Customer(ILogger logger, SampleCustomer customer);
}
