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

public sealed class ProductEndpointTests(ApiFactory factory, PostgresApiFactory postgres)
    : IClassFixture<ApiFactory>, IClassFixture<PostgresApiFactory>
{
    private const string Path = "/api/v1/products";

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.Clone();
    }

    private static string NewSku() => $"SKU-{Guid.NewGuid():N}"[..20];

    private static async Task<(Guid Id, string Version)> CreateAsync(HttpClient client, string sku, decimal price = 5m)
    {
        var response = await client.PostAsJsonAsync(Path, new { sku, name = "Pen", price });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync(response);
        return (body.GetProperty("data").GetProperty("id").GetGuid(), response.Headers.ETag!.Tag);
    }

    // --- tests that touch no table: they run without Docker ---

    [Fact]
    public async Task Create_with_an_invalid_body_returns_400_with_an_error_for_the_failing_field()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.PostAsJsonAsync(Path, new { sku = "SKU-1", name = "", price = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("name", out _));
    }

    [Fact]
    public async Task List_with_a_page_size_above_100_returns_400()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.GetAsync($"{Path}?pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task List_with_an_unknown_sort_field_returns_400()
    {
        using var client = await TestClient.CreateAsync(factory);

        var response = await client.GetAsync($"{Path}?sort=password");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.True(body.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Fact]
    public async Task Requests_without_a_token_return_401_for_every_operation()
    {
        using var client = factory.CreateClient();
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(Path, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsJsonAsync($"{Path}/{id}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync($"{Path}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Requests_without_the_permission_return_403_for_every_operation()
    {
        using var client = await TestClient.CreateAsync(factory, permissions: []);
        var id = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync($"{Path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsJsonAsync(Path, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PutAsJsonAsync($"{Path}/{id}", new { })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.DeleteAsync($"{Path}/{id}")).StatusCode);
    }

    // --- tests that read or write a table: they need the PostgreSQL container ---

    [DockerFact]
    public async Task Create_returns_201_with_location_envelope_and_etag()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var sku = NewSku();

        var response = await client.PostAsJsonAsync(Path, new { sku, name = "Pen", price = 2.5m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync(response);
        var id = body.GetProperty("data").GetProperty("id").GetGuid();
        Assert.EndsWith($"{Path}/{id}", response.Headers.Location!.ToString(), StringComparison.Ordinal);
        Assert.Equal(sku, body.GetProperty("data").GetProperty("sku").GetString());
        Assert.Equal("1", body.GetProperty("meta").GetProperty("apiVersion").GetString());
        Assert.NotNull(response.Headers.ETag);
        Assert.False(body.GetProperty("data").TryGetProperty("createdBy", out _));
    }

    [DockerFact]
    public async Task Get_returns_200_with_the_envelope()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var (id, _) = await CreateAsync(client, NewSku());

        var response = await client.GetAsync($"{Path}/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal(id, body.GetProperty("data").GetProperty("id").GetGuid());
        Assert.True(body.TryGetProperty("meta", out _));
    }

    [DockerFact]
    public async Task List_returns_200_with_paging_meta_and_honours_sort()
    {
        using var client = await TestClient.CreateAsync(postgres, subject: $"lister-{Guid.NewGuid():N}");
        await CreateAsync(client, NewSku(), 3m);
        await CreateAsync(client, NewSku(), 9m);

        var response = await client.GetAsync($"{Path}?page=1&pageSize=10&sort=-price");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync(response);
        var items = body.GetProperty("data").EnumerateArray().ToList();
        Assert.Equal(2, items.Count);
        Assert.Equal(9m, items[0].GetProperty("price").GetDecimal());
        var meta = body.GetProperty("meta");
        Assert.Equal(1, meta.GetProperty("page").GetInt32());
        Assert.Equal(10, meta.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, meta.GetProperty("totalCount").GetInt32());
    }

    [DockerFact]
    public async Task Update_returns_200_and_sets_the_audit_fields()
    {
        var subject = $"updater-{Guid.NewGuid():N}";
        using var client = await TestClient.CreateAsync(postgres, subject: subject);
        var (id, _) = await CreateAsync(client, NewSku());

        var response = await client.PutAsJsonAsync($"{Path}/{id}", new { name = "Marker", price = 4m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Marker", (await ReadAsync(response)).GetProperty("data").GetProperty("name").GetString());
        await using var scope = postgres.Services.CreateAsyncScope();
        var stored = await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<Product>().AsNoTracking().SingleAsync(p => p.Id == id);
        Assert.Equal(subject, stored.CreatedBy);
        Assert.Equal(subject, stored.UpdatedBy);
        Assert.NotEqual(default, stored.CreatedAt);
        Assert.NotNull(stored.UpdatedAt);
    }

    [DockerFact]
    public async Task Update_with_a_wrong_if_match_returns_412()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var (id, _) = await CreateAsync(client, NewSku());
        using var request = new HttpRequestMessage(HttpMethod.Put, $"{Path}/{id}")
        {
            Content = JsonContent.Create(new { name = "Marker", price = 4m }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", "\"4294967295\"");

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [DockerFact]
    public async Task Stale_update_returns_409()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var (id, _) = await CreateAsync(client, NewSku());

        // Context A loads the row, context B changes it and saves, then context A saves its stale copy.
        await using var scopeA = postgres.Services.CreateAsyncScope();
        var contextA = scopeA.ServiceProvider.GetRequiredService<AppDbContext>();
        var stale = await contextA.Set<Product>().SingleAsync(p => p.Id == id);

        await using (var scopeB = postgres.Services.CreateAsyncScope())
        {
            var contextB = scopeB.ServiceProvider.GetRequiredService<AppDbContext>();
            var winner = await contextB.Set<Product>().SingleAsync(p => p.Id == id);
            winner.Rename("Winner");
            await contextB.SaveChangesAsync();
        }

        stale.Rename("Loser");

        await Assert.ThrowsAsync<ConflictException>(() => contextA.SaveChangesAsync());
    }
    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_unique_constraint()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var sku = NewSku();
        await CreateAsync(client, sku);

        var response = await client.PostAsJsonAsync(Path, new { sku, name = "Pen", price = 1m });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [DockerFact]
    public async Task Delete_returns_204_and_then_404()
    {
        using var client = await TestClient.CreateAsync(postgres);
        var (id, _) = await CreateAsync(client, NewSku());

        var deleted = await client.DeleteAsync($"{Path}/{id}");
        var again = await client.GetAsync($"{Path}/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, deleted.Content.Headers.ContentLength ?? 0);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    [DockerFact]
    public async Task Another_users_product_returns_404()
    {
        using var owner = await TestClient.CreateAsync(postgres, subject: $"owner-{Guid.NewGuid():N}");
        using var stranger = await TestClient.CreateAsync(postgres, subject: $"stranger-{Guid.NewGuid():N}");
        var (id, _) = await CreateAsync(owner, NewSku());

        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Path}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PutAsJsonAsync($"{Path}/{id}", new { name = "X", price = 1m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.DeleteAsync($"{Path}/{id}")).StatusCode);
    }

    [DockerFact]
    public async Task Missing_product_returns_404_problem_details()
    {
        using var client = await TestClient.CreateAsync(postgres);

        var response = await client.GetAsync($"{Path}/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadAsync(response);
        Assert.Equal(404, body.GetProperty("status").GetInt32());
        Assert.True(body.TryGetProperty("correlationId", out _));
    }

    [DockerFact]
    public async Task Seeder_run_twice_leaves_the_rows_unchanged()
    {
        await using var first = postgres.Services.CreateAsyncScope();
        await first.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        var before = await CountSeededAsync();

        await using var second = postgres.Services.CreateAsyncScope();
        await second.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        var after = await CountSeededAsync();

        Assert.Equal(3, before);
        Assert.Equal(before, after);
    }

    [DockerFact]
    public async Task Seeded_rows_are_listed_for_the_development_user()
    {
        await using var scope = postgres.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        using var client = await TestClient.CreateAsync(postgres, subject: DevelopmentUsers.SeedOwnerId);

        var response = await client.GetAsync(Path);

        var body = await ReadAsync(response);
        Assert.True(body.GetProperty("meta").GetProperty("totalCount").GetInt32() >= 3);
    }

    private async Task<int> CountSeededAsync()
    {
        await using var scope = postgres.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Set<Product>()
            .CountAsync(p => p.CreatedBy == DevelopmentUsers.SeedOwnerId);
    }
}
