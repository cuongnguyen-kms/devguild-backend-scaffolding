using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Acme.Orders.IntegrationTests.Support;

internal static class TestClient
{
    public static async Task<string> TokenAsync(
        this HttpClient client,
        string subject,
        string[]? permissions = null,
        string? audience = null,
        int? expiresInSeconds = null)
    {
        var response = await client.PostAsJsonAsync(
            "/dev/token",
            new { subject, permissions = permissions ?? [], audience, expiresInSeconds });
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("accessToken").GetString()!;
    }

    public static async Task<HttpClient> AuthenticatedAsync(
        this WebApplicationFactory<Program> factory,
        string subject,
        params string[] permissions)
    {
        var client = factory.CreateClient();
        var token = await client.TokenAsync(subject, permissions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    public static async Task<JsonDocument> ReadJsonAsync(this HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());
}
