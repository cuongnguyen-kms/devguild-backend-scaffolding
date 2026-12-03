using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.Application.Products;

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken);
}
