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

public class ProductEndpointTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly Uri ProductsUrl = new("/api/v1/products", UriKind.Relative);

    [Fact]
    public async Task Create_returns_400_with_an_error_entry_for_the_failing_field()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PostAsJsonAsync(ProductsUrl, new { sku = string.Empty, name = "Pen", price = 1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("1", Assert.Single(response.Headers.GetValues("api-supported-versions")).Split(',')[0].Trim().Split('.')[0]);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("sku", out _));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("traceId").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(json.RootElement.GetProperty("correlationId").GetString()));
    }

    [Fact]
    public async Task Create_returns_400_when_the_price_is_negative()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.PostAsJsonAsync(ProductsUrl, new { sku = "SKU-NEG", name = "Pen", price = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("price", out _));
    }

    [Fact]
    public async Task List_returns_400_when_the_page_size_is_above_the_maximum()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=101", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("pageSize", out _));
    }

    [Fact]
    public async Task List_returns_400_when_the_sort_field_is_unknown()
    {
        using var client = await factory.CreateAuthenticatedClientAsync();

        using var response = await client.GetAsync(new Uri("/api/v1/products?sort=password", UriKind.Relative));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("sort", out _));
    }

    [Theory]
    [InlineData("GET", "/api/v1/products")]
    [InlineData("GET", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    [InlineData("POST", "/api/v1/products")]
    [InlineData("PUT", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    [InlineData("DELETE", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    public async Task Every_operation_returns_401_without_a_token(string method, string path)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/v1/products")]
    [InlineData("GET", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    [InlineData("POST", "/api/v1/products")]
    [InlineData("PUT", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    [InlineData("DELETE", "/api/v1/products/0190a1b2-0000-7000-8000-000000000001")]
    public async Task Every_operation_returns_403_without_the_permission(string method, string path)
    {
        using var client = await factory.CreateAuthenticatedClientAsync(permissions: []);
        using var request = new HttpRequestMessage(new HttpMethod(method), new Uri(path, UriKind.Relative));

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [DockerFact]
    public async Task Crud_operations_return_the_expected_status_codes_and_headers()
    {
        using var client = await factory.CreateAuthenticatedClientAsync($"crud-{Guid.NewGuid():N}");
        var sku = $"SKU-{Guid.NewGuid():N}"[..20];

        using var created = await client.PostAsJsonAsync(ProductsUrl, new { sku, name = "Pen", price = 2.5 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var data = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        var id = data.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/products/{id}", created.Headers.Location?.ToString());
        Assert.NotNull(created.Headers.ETag);
        Assert.False(data.TryGetProperty("createdBy", out _));

        using var fetched = await client.GetAsync(new Uri($"/api/v1/products/{id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
        var envelope = await fetched.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(sku, envelope.GetProperty("data").GetProperty("sku").GetString());
        Assert.Equal("1", envelope.GetProperty("meta").GetProperty("apiVersion").GetString());

        using var listed = await client.GetAsync(new Uri($"/api/v1/products?sku={sku}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);
        var list = await listed.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(list.GetProperty("data").EnumerateArray());
        Assert.Equal(1, list.GetProperty("meta").GetProperty("totalCount").GetInt32());
        Assert.Equal(20, list.GetProperty("meta").GetProperty("pageSize").GetInt32());

        using var updated = await client.PutAsJsonAsync(new Uri($"/api/v1/products/{id}", UriKind.Relative), new { name = "Marker", price = 3 });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var updatedData = (await updated.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
        Assert.Equal("Marker", updatedData.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.String, updatedData.GetProperty("updatedAt").ValueKind);

        using var deleted = await client.DeleteAsync(new Uri($"/api/v1/products/{id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(0, deleted.Content.Headers.ContentLength ?? 0);

        using var missing = await client.GetAsync(new Uri($"/api/v1/products/{id}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var problem = JsonDocument.Parse(await missing.Content.ReadAsStringAsync());
        Assert.Equal(404, problem.RootElement.GetProperty("status").GetInt32());
    }

    [DockerFact]
    public async Task Another_users_product_returns_404_for_get_update_and_delete()
    {
        using var owner = await factory.CreateAuthenticatedClientAsync($"owner-{Guid.NewGuid():N}");
        using var other = await factory.CreateAuthenticatedClientAsync($"other-{Guid.NewGuid():N}");
        using var created = await owner.PostAsJsonAsync(ProductsUrl, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
        var url = new Uri($"/api/v1/products/{id}", UriKind.Relative);

        using var get = await other.GetAsync(url);
        using var put = await other.PutAsJsonAsync(url, new { name = "Hijack", price = 1 });
        using var delete = await other.DeleteAsync(url);

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
    }

    [DockerFact]
    public async Task Duplicate_sku_returns_409_from_the_database_constraint()
    {
        using var client = await factory.CreateAuthenticatedClientAsync($"dup-{Guid.NewGuid():N}");
        var sku = $"SKU-{Guid.NewGuid():N}"[..20];
        using var first = await client.PostAsJsonAsync(ProductsUrl, new { sku, name = "Pen", price = 1 });

        using var second = await client.PostAsJsonAsync(ProductsUrl, new { sku, name = "Pen again", price = 1 });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        using var problem = JsonDocument.Parse(await second.Content.ReadAsStringAsync());
        Assert.Equal(409, problem.RootElement.GetProperty("status").GetInt32());
    }

    [DockerFact]
    public async Task Update_with_a_wrong_if_match_value_returns_412()
    {
        using var client = await factory.CreateAuthenticatedClientAsync($"match-{Guid.NewGuid():N}");
        using var created = await client.PostAsJsonAsync(ProductsUrl, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"/api/v1/products/{id}", UriKind.Relative))
        {
            Content = JsonContent.Create(new { name = "Marker", price = 2 }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", "\"999999\"");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    [DockerFact]
    public async Task Update_with_the_current_if_match_value_returns_200()
    {
        using var client = await factory.CreateAuthenticatedClientAsync($"current-{Guid.NewGuid():N}");
        using var created = await client.PostAsJsonAsync(ProductsUrl, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri($"/api/v1/products/{id}", UriKind.Relative))
        {
            Content = JsonContent.Create(new { name = "Marker", price = 2 }),
        };
        request.Headers.TryAddWithoutValidation("If-Match", created.Headers.ETag!.ToString());

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [DockerFact]
    public async Task Stale_update_returns_409_and_audit_fields_are_filled_on_insert_and_update()
    {
        var subject = $"stale-{Guid.NewGuid():N}";
        using var client = await factory.CreateAuthenticatedClientAsync(subject);
        using var created = await client.PostAsJsonAsync(ProductsUrl, new { sku = $"SKU-{Guid.NewGuid():N}"[..20], name = "Pen", price = 1 });
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("id").GetGuid();

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stale = await db.Set<Product>().SingleAsync(p => p.Id == id);
        Assert.Equal(subject, stale.CreatedBy);
        Assert.NotEqual(default, stale.CreatedAt);
        Assert.Null(stale.UpdatedAt);

        using var updated = await client.PutAsJsonAsync(new Uri($"/api/v1/products/{id}", UriKind.Relative), new { name = "Marker", price = 2 });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        stale.Rename("Stale name");
        await Assert.ThrowsAsync<ConflictException>(() => db.SaveChangesAsync());

        await using var verify = factory.Services.CreateAsyncScope();
        var fresh = await verify.ServiceProvider.GetRequiredService<AppDbContext>().Set<Product>().AsNoTracking().SingleAsync(p => p.Id == id);
        Assert.NotNull(fresh.UpdatedAt);
        Assert.Equal(subject, fresh.UpdatedBy);
    }

    [DockerFact]
    public async Task List_sorts_by_an_allow_listed_field_in_descending_order()
    {
        var subject = $"sort-{Guid.NewGuid():N}";
        using var client = await factory.CreateAuthenticatedClientAsync(subject);
        foreach (var price in new[] { 3, 1, 2 })
        {
            using var created = await client.PostAsJsonAsync(ProductsUrl, new { sku = $"S-{Guid.NewGuid():N}"[..20], name = "Item", price });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        using var response = await client.GetAsync(new Uri("/api/v1/products?sort=-price", UriKind.Relative));

        var prices = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").EnumerateArray()
            .Select(p => p.GetProperty("price").GetDecimal())
            .ToList();
        Assert.Equal([3m, 2m, 1m], prices);
    }

    [DockerFact]
    public async Task Seeder_run_twice_leaves_the_sample_rows_unchanged()
    {
        await using var first = factory.Services.CreateAsyncScope();
        await first.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        var before = await CountSeededAsync();

        await using var second = factory.Services.CreateAsyncScope();
        await second.ServiceProvider.GetRequiredService<IDataSeeder>().SeedAsync(CancellationToken.None);
        var after = await CountSeededAsync();

        Assert.Equal(3, before);
        Assert.Equal(before, after);
    }

    private async Task<int> CountSeededAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<Product>()
            .CountAsync(p => p.CreatedBy == DevelopmentUsers.SeedOwnerId);
    }
}
