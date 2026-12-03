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
    public static IReadOnlyList<string> Allowed { get; } = ["sku", "name", "price"];

    public static bool TryParse(string? sort, out string field, out bool descending)
    {
        field = string.Empty;
        descending = false;
        if (string.IsNullOrWhiteSpace(sort))
        {
            return true;
        }

        descending = sort.StartsWith('-');
        var name = descending ? sort[1..] : sort;
        var match = Allowed.FirstOrDefault(f => string.Equals(f, name, StringComparison.OrdinalIgnoreCase));
        if (match is null)
        {
            return false;
        }

        field = match;
        return true;
    }
}
