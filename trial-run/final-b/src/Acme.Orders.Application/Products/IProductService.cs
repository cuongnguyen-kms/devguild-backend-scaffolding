using Acme.Orders.Application.Common;

namespace Acme.Orders.Application.Products;

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
