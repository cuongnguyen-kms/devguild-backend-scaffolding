namespace Acme.Orders.Application.Products;

/// <summary>The allow-list of sortable fields of the list operation. The Infrastructure repository maps each name to a column.</summary>
public static class ProductQueryFields
{
    public const string Sku = "sku";
    public const string Name = "name";
    public const string Price = "price";

    public static readonly IReadOnlyList<string> Sortable = [Sku, Name, Price];
}
