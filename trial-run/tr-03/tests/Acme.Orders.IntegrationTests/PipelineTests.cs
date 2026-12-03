using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Acme.Orders.Api.Security;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Serilog.Events;

namespace Acme.Orders.IntegrationTests;

public sealed class PipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly string[] AllPermissions = [.. Permissions.All];

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    private static void AssertErrorShape(JsonElement body, int status)
    {
        Assert.Equal(status, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task Liveness_returns_200_and_readiness_returns_503_without_a_database()
    {
        using var client = factory.CreateClient();

        var live = await client.GetAsync("/health/live");
        var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public async Task Versioned_path_reports_supported_versions()
    {
        using var client = await factory.ClientForAsync("u1", Permissions.ProductsRead);

        var response = await client.GetAsync("/api/v1/products/" + Guid.NewGuid());

        Assert.True(response.Headers.Contains("api-supported-versions"));
    }

    [Fact]
    public async Task Unknown_route_with_a_token_returns_404_in_the_error_format()
    {
        using var client = await factory.ClientForAsync("u1", Permissions.ProductsRead);

        var response = await client.GetAsync("/api/v1/unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 404);
    }

    [Fact]
    public async Task Request_without_a_token_returns_401_in_the_error_format()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 401);
    }

    [Fact]
    public async Task Expired_and_wrong_audience_tokens_return_401()
    {
        using var client = factory.CreateClient();
        foreach (var token in new[]
        {
            await factory.TokenAsync("u1", AllPermissions, expiresInSeconds: -3600),
            await factory.TokenAsync("u1", AllPermissions, audience: "another-api"),
        })
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products");
            request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task Missing_permission_returns_403_in_the_error_format()
    {
        using var client = await factory.ClientForAsync("u1", Permissions.ProductsRead);

        var response = await client.DeleteAsync("/api/v1/products/" + Guid.NewGuid());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 403);
    }

    [Fact]
    public async Task Wrong_method_returns_405_with_an_allow_header()
    {
        using var client = await factory.ClientForAsync("u1", AllPermissions);

        var response = await client.PatchAsync("/api/v1/products", JsonContent.Create(new { }));

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
        Assert.True(response.Content.Headers.Allow.Count > 0 || response.Headers.Contains("Allow"));
    }

    [Fact]
    public async Task Unsupported_media_type_returns_415_in_the_error_format()
    {
        using var client = await factory.ClientForAsync("u1", AllPermissions);
        using var content = new StringContent("sku=1", Encoding.UTF8, "text/plain");

        var response = await client.PostAsync("/api/v1/products", content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 415);
    }

    [Fact]
    public async Task Invalid_create_request_returns_400_with_a_field_error()
    {
        using var client = await factory.ClientForAsync("u1", AllPermissions);

        var response = await client.PostAsJsonAsync("/api/v1/products", new { sku = "", name = "Pen", price = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await JsonAsync(response);
        AssertErrorShape(body, 400);
        Assert.True(body.GetProperty("errors").TryGetProperty("sku", out _));
    }

    [Theory]
    [InlineData("pageSize=101")]
    [InlineData("sort=password")]
    [InlineData("page=0")]
    public async Task List_with_a_bad_page_size_or_sort_field_returns_400(string query)
    {
        using var client = await factory.ClientForAsync("u1", Permissions.ProductsRead);

        var response = await client.GetAsync("/api/v1/products?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 400);
    }

    [Fact]
    public async Task Oversized_body_returns_413_and_responses_carry_security_headers()
    {
        using var client = await factory.ClientForAsync("u1", AllPermissions);
        using var content = new StringContent(new string('a', 2_000_000), Encoding.UTF8, "application/json");

        var response = await client.PostAsync("/api/v1/products", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        AssertErrorShape(await JsonAsync(response), 413);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Origin_that_is_not_listed_gets_no_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://evil.example.com");

        var response = await client.SendAsync(request);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Origin_that_is_listed_gets_cors_headers()
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        request.Headers.Add("Origin", "https://app.example.com");

        var response = await client.SendAsync(request);

        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Correlation_id_is_returned_and_written_to_the_logs()
    {
        using var client = await factory.ClientForAsync("u1", AllPermissions);
        var id = "corr-" + Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/products")
        {
            Content = JsonContent.Create(new { sku = "", name = "Pen", price = 1 }),
        };
        request.Headers.Add("X-Correlation-ID", id);
        request.Headers.Authorization = client.DefaultRequestHeaders.Authorization;

        var response = await client.SendAsync(request);

        Assert.Equal(id, response.Headers.GetValues("X-Correlation-ID").Single());
        var body = await JsonAsync(response);
        AssertErrorShape(body, 400);
        Assert.Equal(id, body.GetProperty("correlationId").GetString());
        Assert.Contains(
            factory.Sink.Events,
            e => e.Properties.TryGetValue("correlationId", out var v) && v.ToString().Contains(id, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Unexpected_exception_returns_a_safe_500_and_writes_one_error_log_entry()
    {
        await using var throwing = new ApiFactory { ReplaceProductServiceWith = typeof(ThrowingProductService) };
        using var client = await throwing.ClientForAsync("u1", Permissions.ProductsRead);
        var id = "boom-" + Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/products/" + Guid.NewGuid());
        request.Headers.Add("X-Correlation-ID", id);
        request.Headers.Authorization = client.DefaultRequestHeaders.Authorization;

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await JsonAsync(response);
        AssertErrorShape(body, 500);
        Assert.DoesNotContain("secret internal detail", body.ToString(), StringComparison.Ordinal);
        Assert.Single(throwing.Sink.Events, e => e.Level == LogEventLevel.Error);
    }

    [Fact]
    public async Task Rate_limit_returns_429_with_retry_after_in_the_error_format()
    {
        await using var limited = new ApiFactory();
        limited.ExtraSettings["RateLimit:Permits"] = "3";
        limited.ExtraSettings["RateLimit:WindowSeconds"] = "60";
        using var client = await limited.ClientForAsync("limited-user", Permissions.ProductsRead);

        HttpResponseMessage? last = null;
        for (var i = 0; i < 6; i++)
        {
            last = await client.GetAsync("/api/v1/unknown");
        }

        Assert.Equal(HttpStatusCode.TooManyRequests, last!.StatusCode);
        Assert.True(last.Headers.Contains("Retry-After"));
        AssertErrorShape(await JsonAsync(last), 429);
    }

    [Fact]
    public async Task Swagger_ui_and_openapi_document_list_the_sample_endpoints_without_entity_schemas()
    {
        using var client = factory.CreateClient();

        var index = await client.GetAsync("/swagger/index.html");
        var script = await client.GetStringAsync("/swagger/index.js");
        var document = await client.GetStringAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, index.StatusCode);
        Assert.Contains("/openapi/v1.json", script, StringComparison.Ordinal);
        using var json = JsonDocument.Parse(document);
        var paths = json.RootElement.GetProperty("paths").EnumerateObject().Select(p => p.Name).ToList();
        Assert.Contains("/api/v1/products", paths);
        Assert.Contains("/api/v1/products/{id}", paths);
        Assert.All(paths, p => Assert.Equal(p.ToLowerInvariant(), p));
        Assert.DoesNotContain("\"Product\":", document, StringComparison.Ordinal);
        Assert.Contains("bearer", document, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Missing_required_setting_stops_startup_with_a_message_that_names_the_key()
    {
        await using var broken = new ApiFactory();
        broken.ExtraSettings["Database:Provider"] = "";

        var exception = Assert.ThrowsAny<Exception>(() => broken.CreateClient());

        Assert.Contains("Provider", exception.ToString(), StringComparison.Ordinal);
    }

    private sealed class ThrowingProductService : IProductService
    {
        public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken) => throw Boom();

        public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) => throw Boom();

        public Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken) => throw Boom();

        public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken) => throw Boom();

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => throw Boom();

        private static InvalidOperationException Boom() => new("secret internal detail");
    }
}
