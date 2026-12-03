using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests.Products;

/// <summary>
/// Tests of the sample resource against a real PostgreSQL container. They are skipped when Docker is not available.
/// </summary>
public sealed class ProductsApiTests : IClassFixture<ApiFactory>
{
    private static readonly Uri Collection = new("/api/v1/products", UriKind.Relative);
    private readonly ApiFactory _factory;

    public ProductsApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [DockerFact]
    public async Task Migrations_apply_to_an_empty_database()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await db.Database.MigrateAsync();

        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.True(await db.Database.CanConnectAsync());
    }

    [DockerFact]
    public async Task Crud_flow_passes_through_every_layer_with_the_documented_status_codes()
    {
        await MigrateAsync();
        using var client = await _factory.CreateAuthenticatedClientAsync($"user-{Guid.NewGuid():N}");
        var sku = $"SKU-{Guid.NewGuid():N}"[..20];

        var created = await client.PostAsJsonAsync(Collection, new { sku, name = "Pen", price = 2.5m });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var location = created.Headers.Location;
        Assert.NotNull(location);
        var createdBody = await ReadDataAsync(created);
        var id = createdBody.GetProperty("id").GetGuid();
        Assert.EndsWith($"/api/v1/products/{id}", location.ToString(), StringComparison.Ordinal);
        Assert.NotNull(createdBody.GetProperty("createdAt").GetString());

        var fetched = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        Assert.Equal(sku, (await ReadDataAsync(fetched)).GetProperty("sku").GetString());

        var listed = await client.GetAsync(new Uri("/api/v1/products?page=1&pageSize=20&sort=-price", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        using var listJson = JsonDocument.Parse(await listed.Content.ReadAsStringAsync());
        Assert.Equal(1, listJson.RootElement.GetProperty("meta").GetProperty("totalCount").GetInt32());

        var updated = await client.PutAsJsonAsync(location, new { name = "Marker", price = 3m });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedBody = await ReadDataAsync(updated);
        Assert.Equal("Marker", updatedBody.GetProperty("name").GetString());
        Assert.NotEqual(JsonValueKind.Null, updatedBody.GetProperty("updatedAt").ValueKind);

        var deleted = await client.DeleteAsync(location);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(await deleted.Content.ReadAsByteArrayAsync());

        var gone = await client.GetAsync(location);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_database_constraint()
    {
        await MigrateAsync();
        using var client = await _factory.CreateAuthenticatedClientAsync($"user-{Guid.NewGuid():N}");
        var sku = $"DUP-{Guid.NewGuid():N}"[..20];
        var first = await client.PostAsJsonAsync(Collection, new { sku, name = "Pen", price = 1m });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync(Collection, new { sku, name = "Pen again", price = 1m });

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("application/problem+json", second.Content.Headers.ContentType?.MediaType);
    }

    [DockerFact]
    public async Task Update_with_an_old_row_version_returns_412()
    {
        await MigrateAsync();
        using var client = await _factory.CreateAuthenticatedClientAsync($"user-{Guid.NewGuid():N}");
        var created = await client.PostAsJsonAsync(Collection, new { sku = $"V-{Guid.NewGuid():N}"[..15], name = "Pen", price = 1m });
        var location = created.Headers.Location!;
        using var request = new HttpRequestMessage(HttpMethod.Put, location) { Content = JsonContent.Create(new { name = "Marker", price = 2m }) };
        request.Headers.TryAddWithoutValidation("If-Match", "\"1\"");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [DockerFact]
    public async Task Stale_save_throws_a_conflict_that_the_error_handler_returns_as_409()
    {
        await MigrateAsync();
        var sku = $"STALE-{Guid.NewGuid():N}"[..20];
        await using var first = _factory.Services.CreateAsyncScope();
        await using var second = _factory.Services.CreateAsyncScope();
        var db1 = first.ServiceProvider.GetRequiredService<AppDbContext>();
        var db2 = second.ServiceProvider.GetRequiredService<AppDbContext>();
        await db1.Set<Product>().AddAsync(Product.Create(sku, "Pen", 1m));
        await db1.SaveChangesAsync();
        var id = db1.Set<Product>().Single(p => p.Sku == sku).Id;
        var stale = await db1.Set<Product>().AsTracking().SingleAsync(p => p.Id == id);
        var fresh = await db2.Set<Product>().SingleAsync(p => p.Id == id);
        fresh.Rename("changed by someone else");
        await db2.SaveChangesAsync();

        stale.Rename("my change");

        await Assert.ThrowsAsync<ConflictException>(() => db1.SaveChangesAsync());
    }

    [DockerFact]
    public async Task Audit_fields_are_filled_on_insert_and_update()
    {
        await MigrateAsync();
        var user = $"user-{Guid.NewGuid():N}";
        using var client = await _factory.CreateAuthenticatedClientAsync(user);
        var created = await client.PostAsJsonAsync(Collection, new { sku = $"AUD-{Guid.NewGuid():N}"[..15], name = "Pen", price = 1m });
        var id = (await ReadDataAsync(created)).GetProperty("id").GetGuid();
        await client.PutAsJsonAsync(created.Headers.Location!, new { name = "Marker", price = 2m });

        await using var scope = _factory.Services.CreateAsyncScope();
        var product = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<Product>().AsNoTracking().SingleAsync(p => p.Id == id);

        Assert.Equal(user, product.CreatedBy);
        Assert.Equal(user, product.UpdatedBy);
        Assert.NotEqual(default, product.CreatedAt);
        Assert.NotNull(product.UpdatedAt);
    }

    [DockerFact]
    public async Task Another_users_product_returns_404()
    {
        await MigrateAsync();
        using var owner = await _factory.CreateAuthenticatedClientAsync($"owner-{Guid.NewGuid():N}");
        using var other = await _factory.CreateAuthenticatedClientAsync($"other-{Guid.NewGuid():N}");
        var created = await owner.PostAsJsonAsync(Collection, new { sku = $"OWN-{Guid.NewGuid():N}"[..15], name = "Pen", price = 1m });

        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(created.Headers.Location!)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync(created.Headers.Location!)).StatusCode);
    }

    [DockerFact]
    public async Task Missing_permission_returns_403_and_missing_token_returns_401()
    {
        await MigrateAsync();
        using var readOnly = await _factory.CreateAuthenticatedClientAsync("reader", permissions: ["products:read"]);
        using var anonymous = _factory.CreateClient();

        Assert.Equal(HttpStatusCode.Forbidden, (await readOnly.PostAsJsonAsync(Collection, new { sku = "X", name = "Pen", price = 1m })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(Collection)).StatusCode);
    }

    [DockerFact]
    public async Task Idempotency_key_replays_the_response_and_rejects_a_different_body()
    {
        await MigrateAsync();
        using var client = await _factory.CreateAuthenticatedClientAsync($"user-{Guid.NewGuid():N}");
        var key = Guid.NewGuid().ToString();
        var sku = $"IDEM-{Guid.NewGuid():N}"[..20];

        var first = await PostWithKeyAsync(client, key, new { sku, name = "Pen", price = 1m });
        var replay = await PostWithKeyAsync(client, key, new { sku, name = "Pen", price = 1m });
        var different = await PostWithKeyAsync(client, key, new { sku, name = "Other", price = 9m });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, replay.StatusCode);
        Assert.Equal(
            (await ReadDataAsync(first)).GetProperty("id").GetGuid(),
            (await ReadDataAsync(replay)).GetProperty("id").GetGuid());
        Assert.Equal((HttpStatusCode)422, different.StatusCode);
    }

    [DockerFact]
    public async Task Idempotency_key_that_is_still_in_progress_returns_409()
    {
        await MigrateAsync();
        using var client = await _factory.CreateAuthenticatedClientAsync($"user-{Guid.NewGuid():N}");
        var key = Guid.NewGuid().ToString();
        var body = new { sku = $"CONC-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1m };
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<IIdempotencyStore>();
            var hash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(new object[] { new Acme.Orders.Application.Products.CreateProductRequest(body.sku, body.name, body.price) }))));
            await store.BeginAsync(key, hash, CancellationToken.None);
        }

        var response = await PostWithKeyAsync(client, key, body);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [DockerFact]
    public async Task Seeder_run_twice_changes_nothing()
    {
        await MigrateAsync();
        await using var scope = _factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IDataSeeder>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await seeder.SeedAsync(CancellationToken.None);
        var afterFirst = await db.Set<Product>().CountAsync();
        await seeder.SeedAsync(CancellationToken.None);

        Assert.Equal(afterFirst, await db.Set<Product>().CountAsync());
        Assert.True(afterFirst >= 2);
    }

    [DockerFact]
    public async Task Readiness_returns_503_and_liveness_returns_200_when_the_database_stops()
    {
        await MigrateAsync();
        using var client = _factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(new Uri("/health/ready", UriKind.Relative))).StatusCode);

        await _factory.StopDatabaseAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await client.GetAsync(new Uri("/health/ready", UriKind.Relative))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(new Uri("/health/live", UriKind.Relative))).StatusCode);
    }

    private static async Task<HttpResponseMessage> PostWithKeyAsync(HttpClient client, string key, object body)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Collection) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", key);
        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("data").Clone();
    }

    private async Task MigrateAsync()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}

/// <summary>Spans of the database calls are reported (OBS-05). Skipped without Docker.</summary>
public sealed class TracingTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TracingTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [DockerFact]
    public async Task One_request_shows_http_and_database_spans()
    {
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        }

        var spans = new List<string>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is "Microsoft.AspNetCore" or "Npgsql" or "OpenTelemetry.Instrumentation.EntityFrameworkCore",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity => spans.Add($"{activity.Source.Name}:{activity.OperationName}"),
        };
        ActivitySource.AddActivityListener(listener);
        using var client = await _factory.CreateAuthenticatedClientAsync("trace-user");

        await client.GetAsync(new Uri("/api/v1/products", UriKind.Relative));

        Assert.Contains(spans, s => s.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
        Assert.Contains(spans, s => s.StartsWith("Npgsql", StringComparison.Ordinal) || s.Contains("EntityFrameworkCore", StringComparison.Ordinal));
    }
}
