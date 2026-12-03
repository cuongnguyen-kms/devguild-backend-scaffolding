using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

public sealed class AuthenticationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string ProtectedPath = "/api/v1/products";

    private static async Task<HttpResponseMessage> GetWithTokenAsync(HttpClient client, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ProtectedPath);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task Request_without_a_token_returns_401_problem_details()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(ProtectedPath);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(body.RootElement.TryGetProperty("traceId", out _));
        Assert.True(body.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task Expired_token_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await TestClient.GetTokenAsync(client, expiresInSeconds: -3600);

        var response = await GetWithTokenAsync(client, token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_for_the_wrong_audience_returns_401()
    {
        using var client = factory.CreateClient();
        var token = await TestClient.GetTokenAsync(client, audience: "another-api");

        var response = await GetWithTokenAsync(client, token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Garbage_token_returns_401()
    {
        using var client = factory.CreateClient();

        var response = await GetWithTokenAsync(client, "not-a-token");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Missing_permission_returns_403_problem_details()
    {
        using var client = await TestClient.CreateAsync(factory, permissions: [Permissions.ProductsRead]);

        var response = await client.PostAsync(ProtectedPath, JsonContentFor(new { sku = "SKU-9", name = "Pen", price = 1 }));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(403, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Delete_without_the_delete_permission_returns_403()
    {
        using var client = await TestClient.CreateAsync(factory, permissions: [Permissions.ProductsRead, Permissions.ProductsWrite]);

        var response = await client.DeleteAsync($"{ProtectedPath}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static StringContent JsonContentFor(object value) =>
        new(JsonSerializer.Serialize(value), System.Text.Encoding.UTF8, "application/json");
}
