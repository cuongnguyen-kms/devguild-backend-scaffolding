using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Riok.Mapperly.Abstractions;

namespace Acme.Orders.Application.Products;

public sealed record CreateProductRequest(string Sku, string Name, decimal Price);

public sealed record UpdateProductRequest(string Name, decimal Price);

/// <summary>Query-string request of the List operation (API07.PAG, API07.FLT, API08).</summary>
public sealed record ListProductsRequest(int Page = 1, int PageSize = 20, string? Sort = null, string? Sku = null)
{
    public PagedQuery ToPagedQuery() => new(Page, PageSize, Sort);
}

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    uint Version);

/// <summary>Sort fields that clients may use. Any other field returns 400.</summary>
public static class ProductSortFields
{
    public static readonly IReadOnlyList<string> Allowed = ["sku", "name", "price", "createdAt"];

    /// <summary>Returns the field name without its direction prefix, or null when there is no sort.</summary>
    public static string? FieldOf(string? sort) =>
        string.IsNullOrWhiteSpace(sort) ? null : sort.TrimStart('-');

    public static bool IsDescending(string? sort) => sort is not null && sort.StartsWith('-');
}

[Mapper]
public static partial class ProductMapper
{
    [MapperIgnoreSource(nameof(Product.CreatedBy))]
    [MapperIgnoreSource(nameof(Product.UpdatedBy))]
    public static partial ProductResponse ToResponse(Product entity);
}

public interface IProductRepository : IRepository<Product>
{
    /// <summary>Lists the products of one owner, optionally filtered by SKU.</summary>
    Task<PagedResult<Product>> SearchAsync(PagedQuery query, string? sku, string ownerId, CancellationToken cancellationToken);
}

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
