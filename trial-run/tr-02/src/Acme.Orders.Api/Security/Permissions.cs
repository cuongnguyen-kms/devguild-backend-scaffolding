namespace Acme.Orders.Api.Security;

/// <summary>Every permission of the service, in one place. One authorization policy exists per permission.</summary>
public static class Permissions
{
    public const string ClaimType = "permission";
    public const string ProductsRead = "products:read";
    public const string ProductsWrite = "products:write";
    public const string ProductsDelete = "products:delete";

    public static readonly IReadOnlyList<string> All = [ProductsRead, ProductsWrite, ProductsDelete];
}
