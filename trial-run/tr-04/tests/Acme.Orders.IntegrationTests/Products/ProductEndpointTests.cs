using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests.Products;

public sealed class ProductEndpointTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly string[] AllPermissions = ["products:read", "products:write", "products:delete"];

    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync();

        Assert.Empty(pending);
    }

    [DockerFact]
    public async Task Create_returns_201_with_location_etag_and_envelope()
    {
        using var client = await factory.AuthenticatedAsync("user-create", AllPermissions);

        var response = await CreateAsync(client, "SKU-C1", "Pen", 2m);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.StartsWith("/api/v1/products/", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.NotNull(response.Headers.ETag);
        Assert.Contains("api-supported-versions", response.Headers.Select(h => h.Key.ToLowerInvariant()));
        using var body = await response.ReadJsonAsync();
        Assert.Equal("SKU-C1", body.RootElement.GetProperty("data").GetProperty("sku").GetString());
        Assert.Equal("1.0", body.RootElement.GetProperty("meta").GetProperty("apiVersion").GetString());
    }

    [DockerFact]
    public async Task Get_returns_200_and_unknown_id_returns_404()
    {
        using var client = await factory.AuthenticatedAsync("user-get", AllPermissions);
        var created = await CreateAsync(client, "SKU-G1", "Pen", 2m);
        var location = created.Headers.Location!;

        var found = await client.GetAsync(location);
        var missing = await client.GetAsync(new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var body = await missing.ReadJsonAsync();
        Assert.True(body.RootElement.TryGetProperty("correlationId", out _));
    }

    [DockerFact]
    public async Task Another_users_product_returns_404()
    {
        using var owner = await factory.AuthenticatedAsync("user-owner", AllPermissions);
        using var other = await factory.AuthenticatedAsync("user-other", AllPermissions);
        var created = await CreateAsync(owner, "SKU-O1", "Pen", 2m);

        var response = await other.GetAsync(created.Headers.Location!);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [DockerFact]
    public async Task List_returns_200_with_paging_meta_and_sorts_descending()
    {
        using var client = await factory.AuthenticatedAsync("user-list", AllPermissions);
        await CreateAsync(client, "SKU-L1", "A", 1m);
        await CreateAsync(client, "SKU-L2", "B", 3m);

        var response = await client.GetAsync(new Uri("/api/v1/products?sort=-price&pageSize=10", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        var items = body.RootElement.GetProperty("data");
        Assert.Equal("SKU-L2", items[0].GetProperty("sku").GetString());
        Assert.Equal(2, body.RootElement.GetProperty("meta").GetProperty("totalCount").GetInt32());
        Assert.Equal(10, body.RootElement.GetProperty("meta").GetProperty("pageSize").GetInt32());
    }

    [DockerFact]
    public async Task Update_returns_200_with_the_updated_resource_and_audit_fields_are_set()
    {
        using var client = await factory.AuthenticatedAsync("user-update", AllPermissions);
        var created = await CreateAsync(client, "SKU-U1", "Pen", 2m);
        using var content = TestClient.Json("""{"name":"Marker","price":5}""");

        var response = await client.PutAsync(created.Headers.Location!, content);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.Equal("Marker", body.RootElement.GetProperty("data").GetProperty("name").GetString());
        var id = body.RootElement.GetProperty("data").GetProperty("id").GetGuid();
        await using var scope = factory.Services.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<Product>().AsNoTracking().SingleAsync(p => p.Id == id);
        Assert.Equal("user-update", row.CreatedBy);
        Assert.Equal("user-update", row.UpdatedBy);
        Assert.NotEqual(default, row.CreatedAt);
        Assert.NotNull(row.UpdatedAt);
    }

    [DockerFact]
    public async Task Update_with_a_stale_if_match_returns_412()
    {
        using var client = await factory.AuthenticatedAsync("user-412", AllPermissions);
        var created = await CreateAsync(client, "SKU-412", "Pen", 2m);
        using var request = new HttpRequestMessage(HttpMethod.Put, created.Headers.Location)
        {
            Content = TestClient.Json("""{"name":"Marker","price":5}"""),
        };
        request.Headers.IfMatch.Add(new EntityTagHeaderValue("\"0\""));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [DockerFact]
    public async Task Stale_save_returns_409_from_the_concurrency_token()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var product = Product.Create("SKU-409", "Pen", 2m);
        await db.Set<Product>().AddAsync(product);
        await db.SaveChangesAsync();

        await using var other = factory.Services.CreateAsyncScope();
        var otherDb = other.ServiceProvider.GetRequiredService<AppDbContext>();
        var copy = await otherDb.Set<Product>().SingleAsync(p => p.Id == product.Id);
        copy.Rename("First");
        await otherDb.SaveChangesAsync();

        product.Rename("Second");
        await Assert.ThrowsAsync<ConflictException>(() => db.SaveChangesAsync());
    }

    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_unique_constraint()
    {
        using var client = await factory.AuthenticatedAsync("user-dup", AllPermissions);
        await CreateAsync(client, "SKU-D1", "Pen", 2m);

        var response = await CreateAsync(client, "SKU-D1", "Other", 3m);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [DockerFact]
    public async Task Delete_returns_204_then_404()
    {
        using var client = await factory.AuthenticatedAsync("user-del", AllPermissions);
        var created = await CreateAsync(client, "SKU-X1", "Pen", 2m);

        var first = await client.DeleteAsync(created.Headers.Location!);
        var second = await client.DeleteAsync(created.Headers.Location!);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
        Assert.Empty(await first.Content.ReadAsStringAsync());
    }

    [DockerFact]
    public async Task Negative_price_returns_400()
    {
        using var client = await factory.AuthenticatedAsync("user-neg", AllPermissions);

        var response = await CreateAsync(client, "SKU-N1", "Pen", -1m);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [DockerFact]
    public async Task Idempotency_replays_the_stored_response_for_the_same_key_and_body()
    {
        using var client = await factory.AuthenticatedAsync("user-idem", AllPermissions);

        var first = await CreateAsync(client, "SKU-I1", "Pen", 2m, "key-1");
        var replay = await CreateAsync(client, "SKU-I1", "Pen", 2m, "key-1");

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal(first.Headers.Location, replay.Headers.Location);
        Assert.Equal("true", replay.Headers.GetValues("Idempotent-Replayed").Single());
    }

    [DockerFact]
    public async Task Idempotency_key_with_a_different_body_returns_422()
    {
        using var client = await factory.AuthenticatedAsync("user-idem2", AllPermissions);
        await CreateAsync(client, "SKU-I2", "Pen", 2m, "key-2");

        var response = await CreateAsync(client, "SKU-I3", "Pen", 2m, "key-2");

        Assert.Equal((HttpStatusCode)422, response.StatusCode);
    }

    [DockerFact]
    public async Task Idempotency_concurrent_duplicate_returns_409()
    {
        using var client = await factory.AuthenticatedAsync("user-idem3", AllPermissions);
        const string Body = """{"sku":"SKU-I4","name":"Pen","price":2}""";
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("POST\n/api/v1/products\n" + Body)));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();
            Assert.True(await store.TryBeginAsync("user-idem3:key-3", hash, CancellationToken.None));
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/v1/products", UriKind.Relative))
        {
            Content = TestClient.Json(Body),
        };
        request.Headers.Add("Idempotency-Key", "key-3");
        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [DockerFact]
    public async Task Running_the_seeder_twice_changes_nothing()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await seeder.SeedAsync(CancellationToken.None);
        var first = await db.Set<Product>().CountAsync(p => p.CreatedBy == DevelopmentUsers.SeedOwnerId);
        await seeder.SeedAsync(CancellationToken.None);
        var second = await db.Set<Product>().CountAsync(p => p.CreatedBy == DevelopmentUsers.SeedOwnerId);

        Assert.Equal(first, second);
        Assert.True(first > 0);
    }

    private static async Task<HttpResponseMessage> CreateAsync(HttpClient client, string sku, string name, decimal price, string? idempotencyKey = null)
    {
        var json = $$"""{"sku":"{{sku}}","name":"{{name}}","price":{{price.ToString(System.Globalization.CultureInfo.InvariantCulture)}}}""";
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/v1/products", UriKind.Relative))
        {
            Content = TestClient.Json(json),
        };
        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await client.SendAsync(request);
    }
}
