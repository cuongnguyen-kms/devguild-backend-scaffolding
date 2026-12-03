namespace Acme.Orders.Application.Products;

public sealed record CreateProductRequest(string Sku, string Name, decimal Price);

public sealed record UpdateProductRequest(string Name, decimal Price);

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    uint Version);

public sealed record ListProductsRequest(int Page = 1, int PageSize = 20, string? Sort = null, string? Sku = null);

public static class ProductSortFields
{
    public const string Sku = "sku";
    public const string Name = "name";
    public const string Price = "price";

    public static IReadOnlyList<string> Allowed { get; } = [Sku, Name, Price];

    public static bool IsAllowed(string? sort)
    {
        if (string.IsNullOrEmpty(sort))
        {
            return true;
        }

        var field = sort.StartsWith('-') ? sort[1..] : sort;
        return Allowed.Contains(field, StringComparer.OrdinalIgnoreCase);
    }
}
