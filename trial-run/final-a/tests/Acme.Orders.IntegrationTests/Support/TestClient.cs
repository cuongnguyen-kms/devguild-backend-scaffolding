using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Orders.IntegrationTests.Support;

internal static class TestClient
{
    public static async Task<string> GetTokenAsync(
        this HttpClient client,
        string subject = "dev-user",
        string[]? permissions = null,
        string? audience = null,
        int? expiresInSeconds = null)
    {
        ArgumentNullException.ThrowIfNull(client);

        var response = await client.PostAsJsonAsync(
            new Uri("/dev/token", UriKind.Relative),
            new { subject, permissions = permissions ?? Permissions.All.ToArray(), audience, expiresInSeconds });
        response.EnsureSuccessStatusCode();
        using var json = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    public static async Task<HttpClient> CreateAuthenticatedClientAsync(
        this WebApplicationFactory<Program> factory,
        string subject = "dev-user",
        string[]? permissions = null)
    {
        ArgumentNullException.ThrowIfNull(factory);

        var client = factory.CreateClient();
        var token = await client.GetTokenAsync(subject, permissions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}
