using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public sealed class IdempotencyTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private const string Path = "/api/v1/products";

    private static HttpRequestMessage Create(string key, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, Path) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return request;
    }

    [DockerFact]
    public async Task Replay_returns_the_stored_response_and_creates_nothing_new()
    {
        using var client = await TestClient.CreateAsync(factory, subject: $"idem-{Guid.NewGuid():N}");
        var key = Guid.NewGuid().ToString();
        var body = new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1m };

        var first = await client.SendAsync(Create(key, body));
        var second = await client.SendAsync(Create(key, body));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());
    }

    [DockerFact]
    public async Task Same_key_with_a_different_body_returns_422()
    {
        using var client = await TestClient.CreateAsync(factory, subject: $"idem-{Guid.NewGuid():N}");
        var key = Guid.NewGuid().ToString();

        await client.SendAsync(Create(key, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1m }));
        var second = await client.SendAsync(Create(key, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 2m }));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
    }

    [DockerFact]
    public async Task Concurrent_duplicate_returns_409()
    {
        var subject = $"idem-{Guid.NewGuid():N}";
        using var client = await TestClient.CreateAsync(factory, subject: subject);
        var key = Guid.NewGuid().ToString();
        var payload = JsonSerializer.Serialize(new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1m });
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"POST\n{Path}\n{payload}")));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            // A first request that is still running leaves an "in progress" record.
            await scope.ServiceProvider.GetRequiredService<IIdempotencyStore>().TryBeginAsync($"{subject}:{key}", hash, CancellationToken.None);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, Path)
        {
            Content = new StringContent(payload, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Idempotency-Key", key);
        var duplicate = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [DockerFact]
    public async Task Request_without_the_header_runs_normally_and_stores_nothing()
    {
        using var client = await TestClient.CreateAsync(factory, subject: $"idem-{Guid.NewGuid():N}");

        var response = await client.PostAsJsonAsync(Path, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.False(response.Headers.Contains("Idempotent-Replayed"));
    }
}
