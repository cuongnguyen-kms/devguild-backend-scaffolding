namespace Acme.Orders.Application.Products;

public sealed record CreateProductRequest(string Sku, string Name, decimal Price);

public sealed record UpdateProductRequest(string Name, decimal Price);

public sealed record ListProductsRequest(int Page = 1, int PageSize = 20, string? Sort = null, string? Sku = null);

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    uint Version);
