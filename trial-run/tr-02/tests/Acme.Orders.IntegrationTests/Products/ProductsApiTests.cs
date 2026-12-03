using System.Net;
using System.Net.Http.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Infrastructure;
using Acme.Orders.IntegrationTests.Security;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.IntegrationTests.Products;

/// <summary>
/// The sample resource end to end on a real PostgreSQL container. Every test is skipped, not failed, when Docker is not available.
/// </summary>
public sealed class ProductsApiTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly Uri Collection = new("/api/v1/products", UriKind.Relative);

    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var pending = await db.Database.GetPendingMigrationsAsync();

        Assert.Empty(pending);
    }

    [DockerFact]
    public async Task Readiness_returns_200_when_the_database_is_up()
    {
        var response = await factory.CreateClient().GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [DockerFact]
    public async Task Create_returns_201_with_location_etag_and_the_envelope()
    {
        var client = await UserAsync("create-user");

        var response = await client.PostAsJsonAsync(Collection, NewProduct());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.ReadJsonAsync();
        var id = body.GetProperty("data").GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/products/{id}", response.Headers.Location?.ToString());
        Assert.NotNull(response.Headers.ETag);
        Assert.Equal("1.0", body.GetProperty("meta").GetProperty("apiVersion").GetString());
    }

    [DockerFact]
    public async Task Get_update_list_and_delete_work_for_the_owner()
    {
        var client = await UserAsync("crud-user");
        var created = await CreateAsync(client);

        var get = await client.GetAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative));
        var update = await client.PutAsJsonAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative), new { name = "Renamed", price = 9.5m });
        var list = await client.GetAsync(new Uri("/api/v1/products?pageSize=5&sort=-price", UriKind.Relative));
        var delete = await client.DeleteAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative));
        var afterDelete = await client.GetAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        Assert.Equal("Renamed", (await update.ReadJsonAsync()).GetProperty("data").GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var listBody = await list.ReadJsonAsync();
        Assert.True(listBody.GetProperty("meta").GetProperty("totalCount").GetInt64() >= 1);
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Empty(await delete.Content.ReadAsByteArrayAsync());
        await afterDelete.AssertProblemShapeAsync(404);
    }

    [DockerFact]
    public async Task Another_users_product_returns_404()
    {
        var owner = await UserAsync("owner-user");
        var other = await UserAsync("other-user");
        var created = await CreateAsync(owner);

        var response = await other.GetAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative));

        await response.AssertProblemShapeAsync(404);
    }

    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_unique_constraint()
    {
        var client = await UserAsync("dup-user");
        var request = NewProduct();
        await client.PostAsJsonAsync(Collection, request);

        var second = await client.PostAsJsonAsync(Collection, request);

        await second.AssertProblemShapeAsync(409);
    }

    [DockerFact]
    public async Task Update_with_a_stale_if_match_returns_412()
    {
        var client = await UserAsync("etag-user");
        var created = await CreateAsync(client);
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"/api/v1/products/{created.Id}", UriKind.Relative))
        {
            Content = JsonContent.Create(new { name = "Renamed", price = 1m }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", "\"1\"");

        var response = await client.SendAsync(request);

        await response.AssertProblemShapeAsync(412);
    }

    [DockerFact]
    public async Task Stale_save_returns_409_and_audit_fields_are_filled()
    {
        var client = await UserAsync("stale-user");
        var created = await CreateAsync(client);

        await using var first = factory.Services.CreateAsyncScope();
        var repositoryA = first.ServiceProvider.GetRequiredService<IProductRepository>();
        var unitA = first.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var stale = await repositoryA.GetByIdAsync(created.Id, CancellationToken.None);
        Assert.NotNull(stale);

        var rename = await client.PutAsJsonAsync(new Uri($"/api/v1/products/{created.Id}", UriKind.Relative), new { name = "Winner", price = 2m });
        Assert.Equal(HttpStatusCode.OK, rename.StatusCode);

        stale.Rename("Loser");
        repositoryA.Update(stale);
        await Assert.ThrowsAsync<ConflictException>(() => unitA.SaveChangesAsync(CancellationToken.None));

        await using var check = factory.Services.CreateAsyncScope();
        var stored = await check.ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<Product>().AsNoTracking().SingleAsync(p => p.Id == created.Id);
        Assert.Equal("stale-user", stored.CreatedBy);
        Assert.Equal("stale-user", stored.UpdatedBy);
        Assert.NotEqual(default, stored.CreatedAt);
        Assert.NotNull(stored.UpdatedAt);
    }

    [DockerFact]
    public async Task Idempotency_replays_the_stored_response_and_rejects_a_different_body()
    {
        var client = await UserAsync("idem-user");
        var key = Guid.NewGuid().ToString();
        var request = NewProduct();

        var first = await PostWithKeyAsync(client, key, request);
        var replay = await PostWithKeyAsync(client, key, request);
        var different = await PostWithKeyAsync(client, key, NewProduct());

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await replay.Content.ReadAsStringAsync());
        Assert.True(replay.Headers.Contains("Idempotent-Replayed"));
        await different.AssertProblemShapeAsync(422);
    }

    [DockerFact]
    public async Task Idempotency_store_reports_a_concurrent_duplicate_as_in_progress()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();
        var key = $"concurrent:{Guid.NewGuid()}";

        var first = await store.BeginAsync(key, "hash-1", CancellationToken.None);
        await using var secondScope = factory.Services.CreateAsyncScope();
        var second = await secondScope.ServiceProvider.GetRequiredService<IIdempotencyStore>().BeginAsync(key, "hash-1", CancellationToken.None);

        Assert.Equal(IdempotencyOutcome.Started, first.Outcome);
        Assert.Equal(IdempotencyOutcome.InProgress, second.Outcome);
    }

    [DockerFact]
    public async Task Seeder_run_twice_changes_nothing()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await seeder.SeedAsync(CancellationToken.None);
        var afterFirst = await db.Set<Product>().CountAsync(p => p.Sku.StartsWith("SEED-"));
        await seeder.SeedAsync(CancellationToken.None);
        var afterSecond = await db.Set<Product>().CountAsync(p => p.Sku.StartsWith("SEED-"));

        Assert.Equal(3, afterFirst);
        Assert.Equal(afterFirst, afterSecond);
    }

    private static object NewProduct() => new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 2m };

    private async Task<HttpClient> UserAsync(string subject) =>
        await factory.AuthenticatedClientAsync(subject, PermissionNames.Read, PermissionNames.Write, PermissionNames.Delete);

    private static async Task<ProductResponse> CreateAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(Collection, NewProduct());
        response.EnsureSuccessStatusCode();
        var data = (await response.ReadJsonAsync()).GetProperty("data");
        return System.Text.Json.JsonSerializer.Deserialize<ProductResponse>(data.GetRawText(), System.Text.Json.JsonSerializerOptions.Web)!;
    }

    private static async Task<HttpResponseMessage> PostWithKeyAsync(HttpClient client, string key, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Collection) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }
}
