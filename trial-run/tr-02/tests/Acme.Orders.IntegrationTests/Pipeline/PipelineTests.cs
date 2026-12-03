using System.Net;
using System.Net.Http.Json;
using System.Text;
using Acme.Orders.IntegrationTests.Infrastructure;

namespace Acme.Orders.IntegrationTests.Pipeline;

/// <summary>Checks of the shared request pipeline (SPEC-003). None of them needs a database table, so none needs Docker.</summary>
public sealed class PipelineTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Uri Products = new("/api/v1/products", UriKind.Relative);

    [Fact]
    public async Task Liveness_returns_200()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_returns_503_when_the_database_is_down_and_liveness_stays_200()
    {
        var client = factory.CreateClient();

        var ready = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));
        var live = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task Request_without_a_token_returns_401_in_the_error_format()
    {
        var response = await factory.CreateClient().GetAsync(Products);

        await response.AssertProblemShapeAsync(401);
    }

    [Fact]
    public async Task Expired_token_returns_401()
    {
        var client = factory.CreateClient();
        var token = await client.IssueTokenAsync("user-1", [Security.PermissionNames.Read], expiresInSeconds: -3600);
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await client.GetAsync(Products);

        await response.AssertProblemShapeAsync(401);
    }

    [Fact]
    public async Task Token_for_another_audience_returns_401()
    {
        var client = factory.CreateClient();
        var token = await client.IssueTokenAsync("user-1", [Security.PermissionNames.Read], audience: "someone-else");
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);

        var response = await client.GetAsync(Products);

        await response.AssertProblemShapeAsync(401);
    }

    [Fact]
    public async Task Missing_permission_returns_403_in_the_error_format_with_no_store()
    {
        var client = await factory.AuthenticatedClientAsync("user-1");

        var response = await client.GetAsync(Products);

        await response.AssertProblemShapeAsync(403);
        Assert.Contains("no-store", response.Headers.CacheControl?.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Unknown_route_with_a_token_returns_404_in_the_error_format()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Read);

        var response = await client.GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        await response.AssertProblemShapeAsync(404);
    }

    [Fact]
    public async Task Unknown_route_without_a_token_returns_401_or_404_in_the_error_format()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/api/v1/unknown", UriKind.Relative));

        Assert.True(response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound, $"Got {(int)response.StatusCode}");
        await response.AssertProblemShapeAsync((int)response.StatusCode);
    }

    [Fact]
    public async Task Unsupported_method_returns_405_with_an_allow_header_in_the_error_format()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Read);

        var response = await client.DeleteAsync(Products);

        await response.AssertProblemShapeAsync(405);
        Assert.NotEmpty(response.Content.Headers.Allow);
    }

    [Fact]
    public async Task Unsupported_media_type_returns_415_in_the_error_format()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Write);
        using var content = new StringContent("sku=1", Encoding.UTF8, "text/plain");

        var response = await client.PostAsync(Products, content);

        await response.AssertProblemShapeAsync(415);
    }

    [Fact]
    public async Task Invalid_create_request_returns_400_with_an_error_per_field()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Write);

        var response = await client.PostAsJsonAsync(Products, new { sku = "", name = "", price = -1 });

        await response.AssertProblemShapeAsync(400);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("sku", out _));
        Assert.True(errors.TryGetProperty("name", out _));
        Assert.True(errors.TryGetProperty("price", out _));
    }

    [Fact]
    public async Task Page_size_above_the_maximum_returns_400_and_the_response_reports_the_api_versions()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Read);

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        await response.AssertProblemShapeAsync(400);
        Assert.True(response.Headers.Contains("api-supported-versions"), "api-supported-versions header is missing");
    }

    [Fact]
    public async Task Unknown_sort_field_returns_400()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Read);

        var response = await client.GetAsync(new Uri("/api/v1/products?sort=password", UriKind.Relative));

        await response.AssertProblemShapeAsync(400);
        Assert.True((await response.ReadJsonAsync()).GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact]
    public async Task Oversized_body_returns_413_in_the_error_format()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Write);
        using var content = new ByteArrayContent(new byte[2 * 1024 * 1024]);
        content.Headers.ContentType = new("application/json");

        var response = await client.PostAsync(Products, content);

        await response.AssertProblemShapeAsync(413);
    }

    [Fact]
    public async Task Request_that_reaches_a_database_that_is_down_returns_500_in_the_error_format()
    {
        var client = await factory.AuthenticatedClientAsync("user-1", Security.PermissionNames.Read);

        var response = await client.GetAsync(Products);

        await response.AssertProblemShapeAsync(500);
        Assert.DoesNotContain("Npgsql", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Responses_carry_the_nosniff_header()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task Request_from_an_unlisted_origin_gets_no_cors_headers_and_a_listed_origin_does()
    {
        var client = factory.CreateClient();

        using var unlisted = new HttpRequestMessage(HttpMethod.Get, new Uri("/health/live", UriKind.Relative));
        unlisted.Headers.Add("Origin", "https://evil.example");
        using var listed = new HttpRequestMessage(HttpMethod.Get, new Uri("/health/live", UriKind.Relative));
        listed.Headers.Add("Origin", "http://localhost:3000");

        var unlistedResponse = await client.SendAsync(unlisted);
        var listedResponse = await client.SendAsync(listed);

        Assert.False(unlistedResponse.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.True(listedResponse.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Correlation_id_from_the_request_is_returned_and_one_is_generated_when_missing()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri("/health/live", UriKind.Relative));
        request.Headers.Add("X-Correlation-ID", "test-correlation-1");

        var echoed = await client.SendAsync(request);
        var generated = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        Assert.Equal("test-correlation-1", echoed.Headers.GetValues("X-Correlation-ID").Single());
        Assert.False(string.IsNullOrWhiteSpace(generated.Headers.GetValues("X-Correlation-ID").Single()));
    }

    [Fact]
    public async Task Error_body_carries_the_correlation_id_of_the_request()
    {
        var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, Products);
        request.Headers.Add("X-Correlation-ID", "test-correlation-2");

        var response = await client.SendAsync(request);

        Assert.Equal("test-correlation-2", (await response.ReadJsonAsync()).GetProperty("correlationId").GetString());
    }

    [Fact]
    public async Task Request_over_the_rate_limit_returns_429_with_retry_after_in_the_error_format()
    {
        using var limited = factory.WithWebHostBuilder(b => b.UseSetting("RateLimit:Permits", "3"));
        var client = limited.CreateClient();

        HttpResponseMessage? last = null;
        for (var i = 0; i < 4; i++)
        {
            last = await client.GetAsync(new Uri("/health/live", UriKind.Relative));
        }

        Assert.NotNull(last);
        await last.AssertProblemShapeAsync(429);
        Assert.True(last.Headers.Contains("Retry-After"));
    }
}
