using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Acme.Orders.Api.Security;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.IntegrationTests.Support;

namespace Acme.Orders.IntegrationTests;

/// <summary>
/// Contract tests that run the real pipeline, endpoints, filters and error handler with a stub application service,
/// so they need no database. The database variants are in <c>ProductsApiTests</c>.
/// </summary>
public sealed class ApiContractTests : IClassFixture<ApiContractTests.StubFactory>
{
    private static readonly Guid KnownId = Guid.Parse("0190aaaa-0000-7000-8000-000000000001");
    private static readonly Guid MissingId = Guid.Parse("0190aaaa-0000-7000-8000-000000000002");
    private static readonly Guid ConflictId = Guid.Parse("0190aaaa-0000-7000-8000-000000000003");
    private static readonly string[] AllPermissions = [.. Permissions.All];

    private readonly StubFactory _factory;

    public ApiContractTests(StubFactory factory) => _factory = factory;

    public sealed class StubFactory : ApiFactory
    {
        public StubFactory() => ReplaceProductServiceWith = typeof(StubProductService);
    }

    private static ProductResponse Sample(Guid id) => new(id, "SKU-1", "Pen", 1.5m, DateTimeOffset.UnixEpoch, null, 7);

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response)
    {
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.Clone();
    }

    [Fact]
    public async Task Get_returns_200_in_the_success_envelope_with_an_etag()
    {
        using var client = await _factory.ClientForAsync("u1", AllPermissions);

        var response = await client.GetAsync($"/api/v1/products/{KnownId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await JsonAsync(response);
        Assert.Equal("SKU-1", body.GetProperty("data").GetProperty("sku").GetString());
        Assert.Equal("1", body.GetProperty("meta").GetProperty("apiVersion").GetString());
        Assert.Equal("\"7\"", response.Headers.ETag?.Tag);
    }

    [Fact]
    public async Task List_returns_200_with_paging_meta()
    {
        using var client = await _factory.ClientForAsync("u1", AllPermissions);

        var response = await client.GetAsync("/api/v1/products?page=1&pageSize=20&sort=-price");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await JsonAsync(response);
        Assert.Equal(JsonValueKind.Array, body.GetProperty("data").ValueKind);
        Assert.Equal(1, body.GetProperty("meta").GetProperty("totalCount").GetInt32());
        Assert.Equal(20, body.GetProperty("meta").GetProperty("pageSize").GetInt32());
    }

    [Fact]
    public async Task Create_returns_201_with_location_and_envelope()
    {
        using var client = await _factory.ClientForAsync("u1", AllPermissions);

        var response = await client.PostAsJsonAsync("/api/v1/products", new { sku = "SKU-1", name = "Pen", price = 1.5m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.StartsWith("/api/v1/products/", response.Headers.Location?.ToString(), StringComparison.Ordinal);
        Assert.Equal("SKU-1", (await JsonAsync(response)).GetProperty("data").GetProperty("sku").GetString());
    }

    [Fact]
    public async Task Update_returns_200_and_delete_returns_204_without_a_body()
    {
        using var client = await _factory.ClientForAsync("u1", AllPermissions);

        var updated = await client.PutAsJsonAsync($"/api/v1/products/{KnownId}", new { name = "Pencil", price = 2 });
        var deleted = await client.DeleteAsync($"/api/v1/products/{KnownId}");

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(string.Empty, await deleted.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Missing_product_returns_404_conflict_returns_409_and_old_version_returns_412_in_the_error_format()
    {
        using var client = await _factory.ClientForAsync("u1", AllPermissions);

        var notFound = await client.GetAsync($"/api/v1/products/{MissingId}");
        var conflict = await client.PutAsJsonAsync($"/api/v1/products/{ConflictId}", new { name = "X", price = 1 });
        using var staleRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/products/{KnownId}") { Content = JsonContent.Create(new { name = "X", price = 1 }) };
        staleRequest.Headers.TryAddWithoutValidation("If-Match", "\"99\"");
        var stale = await client.SendAsync(staleRequest);

        foreach (var (response, status) in new[] { (notFound, 404), (conflict, 409), (stale, 412) })
        {
            Assert.Equal(status, (int)response.StatusCode);
            var body = await JsonAsync(response);
            Assert.Equal(status, body.GetProperty("status").GetInt32());
            Assert.False(string.IsNullOrEmpty(body.GetProperty("traceId").GetString()));
            Assert.False(string.IsNullOrEmpty(body.GetProperty("correlationId").GetString()));
        }
    }

    [Fact]
    public async Task Another_users_resource_returns_404_for_the_caller()
    {
        using var client = await _factory.ClientForAsync("someone-else", AllPermissions);

        var response = await client.GetAsync($"/api/v1/products/{MissingId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    public sealed class StubProductService : IProductService
    {
        public Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Sample(KnownId) with { Sku = request.Sku });

        public Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
            id == KnownId ? Task.FromResult(Sample(id)) : throw new NotFoundException("Product not found.");

        public Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new PagedResult<ProductResponse>([Sample(KnownId)], request.Page, request.PageSize, 1));

        public Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken)
        {
            if (id == ConflictId)
            {
                throw new ConflictException("The record was changed by someone else.");
            }

            if (expectedVersion is not null && expectedVersion != 7)
            {
                throw new PreconditionFailedException("Version differs.");
            }

            return Task.FromResult(Sample(id) with { Name = request.Name });
        }

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
