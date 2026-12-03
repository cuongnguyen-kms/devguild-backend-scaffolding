using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.Application.Products;

public sealed class ProductService(IProductRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser) : IProductService
{
    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var entity = Product.Create(request.Sku, request.Name, request.Price);
        await repository.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await GetOwnedAsync(id, cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken)
    {
        var page = await repository.SearchAsync(currentUser.Id, request, cancellationToken);
        return new PagedResult<ProductResponse>(
            [.. page.Items.Select(ProductMapper.ToResponse)],
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    public async Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken)
    {
        var entity = await GetOwnedAsync(id, cancellationToken);
        if (expectedVersion is { } expected && expected != entity.Version)
        {
            throw new PreconditionFailedException("The If-Match value does not match the current version.");
        }

        entity.Rename(request.Name);
        entity.ChangePrice(request.Price);
        repository.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await GetOwnedAsync(id, cancellationToken);
        repository.Delete(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Product> GetOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.CreatedBy != currentUser.Id)
        {
            throw new NotFoundException("Product not found.");
        }

        return entity;
    }
}
