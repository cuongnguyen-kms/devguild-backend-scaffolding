namespace Acme.Orders.IntegrationTests.Security;

/// <summary>The permission names the tests ask for. They mirror <c>Acme.Orders.Api.Security.Permissions</c>.</summary>
internal static class PermissionNames
{
    public const string Read = Api.Security.Permissions.ProductsRead;
    public const string Write = Api.Security.Permissions.ProductsWrite;
    public const string Delete = Api.Security.Permissions.ProductsDelete;
}
