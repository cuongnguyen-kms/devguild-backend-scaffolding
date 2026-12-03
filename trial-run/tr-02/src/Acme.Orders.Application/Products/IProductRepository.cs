using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.Application.Products;

public interface IProductRepository : IRepository<Product>
{
    /// <summary>Lists the products created by <paramref name="owner"/>, filtered by SKU and sorted by an allow-listed field.</summary>
    Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken);
}
