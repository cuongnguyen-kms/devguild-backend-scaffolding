using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Orders.IntegrationTests.Support;

internal static class TestClient
{
    public static readonly string[] AllPermissions = [Permissions.ProductsRead, Permissions.ProductsWrite, Permissions.ProductsDelete];

    public static async Task<string> GetTokenAsync(
        HttpClient client,
        string subject = "user-1",
        string[]? permissions = null,
        int? expiresInSeconds = null,
        string? audience = null)
    {
        var response = await client.PostAsJsonAsync(
            "/dev/token",
            new { subject, permissions = permissions ?? AllPermissions, audience, expiresInSeconds });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    public static async Task<HttpClient> CreateAsync<T>(
        WebApplicationFactory<T> factory,
        string subject = "user-1",
        string[]? permissions = null)
        where T : class
    {
        var client = factory.CreateClient();
        var token = await GetTokenAsync(client, subject, permissions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
