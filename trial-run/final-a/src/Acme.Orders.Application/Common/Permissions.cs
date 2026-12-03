namespace Acme.Orders.Application.Common;

public static class Permissions
{
    public const string ProductsRead = "products:read";
    public const string ProductsWrite = "products:write";
    public const string ProductsDelete = "products:delete";

    public static IReadOnlyList<string> All { get; } = [ProductsRead, ProductsWrite, ProductsDelete];
}
