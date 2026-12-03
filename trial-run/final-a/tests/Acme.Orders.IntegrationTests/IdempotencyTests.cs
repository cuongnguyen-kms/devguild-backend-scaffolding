using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests;

public class IdempotencyTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly Uri ProductsUrl = new("/api/v1/products", UriKind.Relative);

    [DockerFact]
    public async Task Replay_with_the_same_key_and_body_returns_the_stored_response_and_creates_nothing_new()
    {
        var subject = $"idem-{Guid.NewGuid():N}";
        var key = Guid.NewGuid().ToString();
        var body = NewBody();
        using var client = await factory.CreateAuthenticatedClientAsync(subject);

        using var first = await PostAsync(client, key, body);
        using var second = await PostAsync(client, key, body);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal("true", Assert.Single(second.Headers.GetValues("Idempotent-Replayed")));
        using var list = await client.GetAsync(ProductsUrl);
        var items = (await list.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetArrayLength();
        Assert.Equal(1, items);
    }

    [DockerFact]
    public async Task Same_key_with_a_different_body_returns_422()
    {
        var key = Guid.NewGuid().ToString();
        using var client = await factory.CreateAuthenticatedClientAsync($"idem-{Guid.NewGuid():N}");

        using var first = await PostAsync(client, key, NewBody());
        using var second = await PostAsync(client, key, NewBody());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        using var problem = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(422, problem.RootElement.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.RootElement.GetProperty("correlationId").GetString()));
    }

    [DockerFact]
    public async Task Concurrent_duplicate_while_the_first_request_is_in_progress_returns_409()
    {
        var subject = $"idem-{Guid.NewGuid():N}";
        var key = Guid.NewGuid().ToString();
        var body = NewBody();
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var began = await scope.ServiceProvider.GetRequiredService<IIdempotencyStore>()
                .TryBeginAsync($"{subject}:{key}", HashOf(body), CancellationToken.None);
            Assert.True(began);
        }

        using var client = await factory.CreateAuthenticatedClientAsync(subject);
        using var response = await PostAsync(client, key, body);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [DockerFact]
    public async Task Failed_request_releases_the_key_so_the_client_can_retry()
    {
        var key = Guid.NewGuid().ToString();
        using var client = await factory.CreateAuthenticatedClientAsync($"idem-{Guid.NewGuid():N}");

        using var invalid = await PostAsync(client, key, """{"sku":"","name":"Pen","price":1}""");
        using var retry = await PostAsync(client, key, NewBody());

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.Created, retry.StatusCode);
    }

    [DockerFact]
    public async Task Two_users_can_use_the_same_header_value_without_sharing_a_record()
    {
        var key = Guid.NewGuid().ToString();
        using var alice = await factory.CreateAuthenticatedClientAsync($"alice-{Guid.NewGuid():N}");
        using var bob = await factory.CreateAuthenticatedClientAsync($"bob-{Guid.NewGuid():N}");

        using var first = await PostAsync(alice, key, NewBody());
        using var second = await PostAsync(bob, key, NewBody());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.False(second.Headers.Contains("Idempotent-Replayed"));
    }

    [DockerFact]
    public async Task Request_without_the_header_runs_normally_and_stores_nothing()
    {
        using var client = await factory.CreateAuthenticatedClientAsync($"idem-{Guid.NewGuid():N}");

        using var first = await client.PostAsync(ProductsUrl, new StringContent(NewBody(), Encoding.UTF8, "application/json"));
        using var second = await client.PostAsync(ProductsUrl, new StringContent(NewBody(), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.False(second.Headers.Contains("Idempotent-Replayed"));
    }

    private static string NewBody() =>
        JsonSerializer.Serialize(new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1 });

    private static string HashOf(string body)
    {
        var bytes = Encoding.UTF8.GetBytes($"POST\n/api/v1/products\n{body}");
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string key, string body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, ProductsUrl)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Idempotency-Key", key);
        return client.SendAsync(request);
    }
}
