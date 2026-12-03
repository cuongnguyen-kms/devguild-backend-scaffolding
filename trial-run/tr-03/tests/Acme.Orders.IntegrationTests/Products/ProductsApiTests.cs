using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Api.Security;
using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests.Products;

public sealed class ProductsApiTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly string[] AllPermissions = [.. Permissions.All];

    private static string NewSku() => "SKU-" + Guid.NewGuid().ToString("N")[..12];

    private static async Task<JsonElement> DataAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("data").Clone();
    }

    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync();

        Assert.Empty(pending);
    }

    [DockerFact]
    public async Task Create_get_list_update_and_delete_work_end_to_end()
    {
        using var client = await factory.ClientForAsync("owner-1", AllPermissions);
        var sku = NewSku();

        var created = await client.PostAsJsonAsync("/api/v1/products", new { sku, name = "Pen", price = 1.5m });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location!.ToString();
        var data = await DataAsync(created);
        Assert.Equal(sku, data.GetProperty("sku").GetString());
        Assert.StartsWith("/api/v1/products/", location, StringComparison.Ordinal);
        Assert.NotNull(created.Headers.ETag);

        var fetched = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);

        var listed = await client.GetAsync($"/api/v1/products?sku={sku}&sort=-price");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        using (var doc = JsonDocument.Parse(await listed.Content.ReadAsStringAsync()))
        {
            Assert.Equal(1, doc.RootElement.GetProperty("meta").GetProperty("totalCount").GetInt32());
            Assert.Single(doc.RootElement.GetProperty("data").EnumerateArray());
        }

        var updated = await client.PutAsJsonAsync(location, new { name = "Pencil", price = 2m });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedData = await DataAsync(updated);
        Assert.Equal("Pencil", updatedData.GetProperty("name").GetString());
        Assert.NotNull(updatedData.GetProperty("updatedAt").GetString());

        var deleted = await client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, deleted.Content.Headers.ContentLength ?? 0);

        var gone = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_unique_constraint()
    {
        using var client = await factory.ClientForAsync("owner-1", AllPermissions);
        var sku = NewSku();
        await client.PostAsJsonAsync("/api/v1/products", new { sku, name = "Pen", price = 1 });

        var second = await client.PostAsJsonAsync("/api/v1/products", new { sku, name = "Pen again", price = 1 });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [DockerFact]
    public async Task Stale_update_returns_409_and_audit_fields_are_filled()
    {
        using var client = await factory.ClientForAsync("owner-1", AllPermissions);
        var created = await client.PostAsJsonAsync("/api/v1/products", new { sku = NewSku(), name = "Pen", price = 1 });
        var id = (await DataAsync(created)).GetProperty("id").GetGuid();

        await using var scope1 = factory.Services.CreateAsyncScope();
        await using var scope2 = factory.Services.CreateAsyncScope();
        var db1 = scope1.ServiceProvider.GetRequiredService<AppDbContext>();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        var first = await db1.Set<Product>().SingleAsync(p => p.Id == id);
        var second = await db2.Set<Product>().SingleAsync(p => p.Id == id);
        first.Rename("first writer");
        second.Rename("second writer");
        await db1.SaveChangesAsync();

        await Assert.ThrowsAsync<ConflictException>(() => db2.SaveChangesAsync());

        Assert.NotEqual(default, first.CreatedAt);
        Assert.Equal("owner-1", first.CreatedBy);
        Assert.NotNull(first.UpdatedAt);
        Assert.Equal("system", first.UpdatedBy);
    }

    [DockerFact]
    public async Task If_match_with_an_old_version_returns_412()
    {
        using var client = await factory.ClientForAsync("owner-1", AllPermissions);
        var created = await client.PostAsJsonAsync("/api/v1/products", new { sku = NewSku(), name = "Pen", price = 1 });
        var location = created.Headers.Location!.ToString();
        using var request = new HttpRequestMessage(HttpMethod.Put, location) { Content = JsonContent.Create(new { name = "X", price = 1 }) };
        request.Headers.TryAddWithoutValidation("If-Match", "\"1\"");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [DockerFact]
    public async Task Another_users_product_returns_404_and_a_missing_token_returns_401()
    {
        using var owner = await factory.ClientForAsync("owner-1", AllPermissions);
        using var other = await factory.ClientForAsync("owner-2", AllPermissions);
        var created = await owner.PostAsJsonAsync("/api/v1/products", new { sku = NewSku(), name = "Pen", price = 1 });
        var location = created.Headers.Location!.ToString();

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(location)).StatusCode);
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(location)).StatusCode);
    }

    [DockerFact]
    public async Task Idempotency_key_replays_rejects_a_different_body_and_a_concurrent_duplicate()
    {
        using var client = await factory.ClientForAsync("owner-1", AllPermissions);
        var key = Guid.NewGuid().ToString();
        var sku = NewSku();

        async Task<HttpResponseMessage> SendAsync(object body, string idempotencyKey)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/products") { Content = JsonContent.Create(body) };
            request.Headers.Add("Idempotency-Key", idempotencyKey);
            return await client.SendAsync(request);
        }

        var first = await SendAsync(new { sku, name = "Pen", price = 1 }, key);
        var replay = await SendAsync(new { sku, name = "Pen", price = 1 }, key);
        var mismatch = await SendAsync(new { sku, name = "Other", price = 2 }, key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.True(replay.Headers.Contains("Idempotent-Replayed"));
        Assert.Equal(first.Headers.Location, replay.Headers.Location);
        Assert.Equal((HttpStatusCode)422, mismatch.StatusCode);

        var concurrentKey = Guid.NewGuid().ToString();
        var results = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SendAsync(new { sku = NewSku(), name = "Pen", price = 1 }, concurrentKey)));
        Assert.Contains(results, r => r.StatusCode == HttpStatusCode.Conflict || r.StatusCode == (HttpStatusCode)422 || r.Headers.Contains("Idempotent-Replayed"));
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.Created && !r.Headers.Contains("Idempotent-Replayed"));
    }

    [DockerFact]
    public async Task Running_the_seeder_twice_changes_nothing()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await seeder.SeedAsync(CancellationToken.None);
        var afterFirst = await db.Set<Product>().CountAsync();
        await seeder.SeedAsync(CancellationToken.None);
        var afterSecond = await db.Set<Product>().CountAsync();

        Assert.Equal(afterFirst, afterSecond);
        using var client = await factory.ClientForAsync(DevelopmentUsers.SeedOwnerId, Permissions.ProductsRead);
        var listed = await client.GetAsync("/api/v1/products?sku=SEED-PEN");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
    }

    [DockerFact]
    public async Task Readiness_returns_200_when_the_database_is_up()
    {
        using var client = factory.CreateClient();

        var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }
}
