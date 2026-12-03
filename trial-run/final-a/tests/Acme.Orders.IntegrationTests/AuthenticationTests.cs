using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
namespace Acme.Orders.IntegrationTests;

public class AuthenticationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Uri ProductsUrl = new("/api/v1/products", UriKind.Relative);

    [Fact]
    public async Task Request_without_a_token_returns_401()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_with_an_expired_token_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await client.GetTokenAsync(expiresInSeconds: -3600);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_with_a_token_for_another_audience_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await client.GetTokenAsync(audience: "another-api");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_with_a_token_that_was_not_signed_by_this_service_returns_401()
    {
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not.a.token");

        using var response = await client.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Request_with_a_token_but_without_the_permission_returns_403()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(permissions: [Permissions.ProductsWrite]);

        using var response = await client.GetAsync(ProductsUrl);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(403, json.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task Request_with_a_valid_token_and_permission_reaches_the_endpoint()
    {
        using var client = await factory.CreateAuthenticatedClientAsync(permissions: [Permissions.ProductsRead]);

        using var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Development_token_endpoint_is_not_available_outside_development()
    {
        using var staging = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Staging");
            b.UseSetting("Authentication:Authority", "https://issuer.example/");
        });
        using var client = staging.CreateClient();

        using var response = await client.PostAsync(
            new Uri("/dev/token", UriKind.Relative),
            new StringContent("{\"subject\":\"x\"}", new MediaTypeHeaderValue("application/json")));

        Assert.NotEqual(HttpStatusCode.OK, response.StatusCode);
    }
}
