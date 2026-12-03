using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Acme.Orders.IntegrationTests.Products;

internal sealed class InMemoryProductService : IProductService
{
    private readonly ConcurrentDictionary<Guid, ProductResponse> _items = new();

    public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Sku == "DUP")
        {
            throw new ConflictException("duplicate");
        }

        var item = new ProductResponse(Guid.CreateVersion7(), request.Sku, request.Name, request.Price, DateTimeOffset.UtcNow, null, 7);
        _items[item.Id] = item;
        return Task.FromResult(item);
    }

    public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_items.TryGetValue(id, out var item) ? item : throw new NotFoundException("missing"));

    public Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var all = _items.Values.ToList();
        return Task.FromResult(new PagedResult<ProductResponse>(all, request.Page, request.PageSize, all.Count));
    }

    public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var current = GetAsync(id, cancellationToken).Result;
        if (expectedVersion is { } v && v != current.Version)
        {
            throw new PreconditionFailedException("stale");
        }

        var updated = current with { Name = request.Name, Price = request.Price, UpdatedAt = DateTimeOffset.UtcNow };
        _items[id] = updated;
        return Task.FromResult(updated);
    }

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (!_items.TryRemove(id, out _))
        {
            throw new NotFoundException("missing");
        }

        return Task.CompletedTask;
    }
}

public sealed class InMemoryServiceApiFactory : ApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(s => s.AddSingleton<IProductService, InMemoryProductService>());
    }
}

// These tests run the real HTTP pipeline (routing, filters, envelope, error format, authorization)
// over an in-memory application service, so they need no database.
public sealed class ProductHttpContractTests(InMemoryServiceApiFactory factory) : IClassFixture<InMemoryServiceApiFactory>
{
    private static readonly string[] All = ["products:read", "products:write", "products:delete"];

    [Fact]
    public async Task Create_returns_201_with_location_etag_and_envelope()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);

        var response = await Create(client, "SKU-1");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.StartsWith("/api/v1/products/", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.Equal("\"7\"", response.Headers.ETag!.Tag);
        Assert.True(response.Headers.Contains("api-supported-versions"));
        using var body = await response.ReadJsonAsync();
        Assert.Equal("SKU-1", body.RootElement.GetProperty("data").GetProperty("sku").GetString());
        Assert.Equal("1.0", body.RootElement.GetProperty("meta").GetProperty("apiVersion").GetString());
    }

    [Fact]
    public async Task Get_returns_200_with_envelope_and_unknown_id_returns_404_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);
        var created = await Create(client, "SKU-2");

        var found = await client.GetAsync(created.Headers.Location);
        var missing = await client.GetAsync(new Uri($"/api/v1/products/{Guid.NewGuid()}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, found.StatusCode);
        using var foundBody = await found.ReadJsonAsync();
        Assert.True(foundBody.RootElement.TryGetProperty("data", out _));
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var missingBody = await missing.ReadJsonAsync();
        Assert.True(missingBody.RootElement.TryGetProperty("traceId", out _));
        Assert.True(missingBody.RootElement.TryGetProperty("correlationId", out _));
    }

    [Fact]
    public async Task List_returns_200_with_paging_meta()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);
        await Create(client, "SKU-3");

        var response = await client.GetAsync(new Uri("/api/v1/products?pageSize=100&sort=-price", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        var meta = body.RootElement.GetProperty("meta");
        Assert.Equal(100, meta.GetProperty("pageSize").GetInt32());
        Assert.True(meta.GetProperty("totalCount").GetInt64() >= 1);
        Assert.Equal(System.Text.Json.JsonValueKind.Array, body.RootElement.GetProperty("data").ValueKind);
    }

    [Fact]
    public async Task Update_returns_200_with_the_updated_resource_and_412_for_a_stale_if_match()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);
        var created = await Create(client, "SKU-4");

        var ok = await client.PutAsync(created.Headers.Location, TestClient.Json("""{"name":"Marker","price":5}"""));
        using var stale = new HttpRequestMessage(HttpMethod.Put, created.Headers.Location)
        {
            Content = TestClient.Json("""{"name":"Marker","price":5}"""),
        };
        stale.Headers.IfMatch.Add(new EntityTagHeaderValue("\"1\""));
        var precondition = await client.SendAsync(stale);

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        using var body = await ok.ReadJsonAsync();
        Assert.Equal("Marker", body.RootElement.GetProperty("data").GetProperty("name").GetString());
        Assert.Equal(HttpStatusCode.PreconditionFailed, precondition.StatusCode);
    }

    [Fact]
    public async Task Conflict_from_the_service_returns_409_in_the_error_format()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);

        var response = await Create(client, "DUP");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var body = await response.ReadJsonAsync();
        Assert.Equal(409, body.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    public async Task Delete_returns_204_with_no_body_then_404()
    {
        using var client = await factory.AuthenticatedAsync("u1", All);
        var created = await Create(client, "SKU-5");

        var first = await client.DeleteAsync(created.Headers.Location);
        var second = await client.DeleteAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Empty(await first.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.NotFound, second.StatusCode);
    }

    [Fact]
    public async Task Create_without_the_write_permission_returns_403()
    {
        using var client = await factory.AuthenticatedAsync("u1", "products:read");

        var response = await Create(client, "SKU-6");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> Create(HttpClient client, string sku) =>
        await client.PostAsync(
            new Uri("/api/v1/products", UriKind.Relative),
            TestClient.Json($$"""{"sku":"{{sku}}","name":"Pen","price":2}"""));
}
