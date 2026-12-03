using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Acme.Orders.IntegrationTests.Infrastructure;

internal static class ApiClientExtensions
{
    public static async Task<string> IssueTokenAsync(
        this HttpClient client,
        string subject,
        string[]? permissions = null,
        string? audience = null,
        int? expiresInSeconds = null)
    {
        var response = await client.PostAsJsonAsync(
            new Uri("/dev/token", UriKind.Relative),
            new { subject, permissions = permissions ?? [], audience, expiresInSeconds });
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("accessToken").GetString()!;
    }

    public static async Task<HttpClient> AuthenticatedClientAsync(this ApiFactory factory, string subject, params string[] permissions)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var client = factory.CreateClient();
        var token = await client.IssueTokenAsync(subject, permissions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response)
    {
        ArgumentNullException.ThrowIfNull(response);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    public static async Task AssertProblemShapeAsync(this HttpResponseMessage response, int expectedStatus)
    {
        ArgumentNullException.ThrowIfNull(response);
        Assert.Equal(expectedStatus, (int)response.StatusCode);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType?.ToString(), StringComparison.Ordinal);
        var body = await response.ReadJsonAsync();
        Assert.Equal(expectedStatus, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("title", out _), "title is missing");
        Assert.True(body.TryGetProperty("traceId", out var traceId) && !string.IsNullOrEmpty(traceId.GetString()), "traceId is missing");
        Assert.True(body.TryGetProperty("correlationId", out var correlationId) && !string.IsNullOrEmpty(correlationId.GetString()), "correlationId is missing");
    }
}
