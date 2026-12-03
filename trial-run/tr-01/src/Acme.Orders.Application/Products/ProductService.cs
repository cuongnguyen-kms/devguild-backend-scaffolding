using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.Application.Products;

public sealed class ProductService(IProductRepository repository, IUnitOfWork unitOfWork, ICurrentUser currentUser) : IProductService
{
    public async Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var entity = Product.Create(request.Sku, request.Name, request.Price);
        await repository.AddAsync(entity, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await FindOwnedAsync(id, cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var page = await repository.SearchAsync(request.ToPagedQuery(), request.Sku, currentUser.Id, cancellationToken);
        return page.Map(ProductMapper.ToResponse);
    }

    public async Task<ProductResponse> UpdateAsync(
        Guid id,
        UpdateProductRequest request,
        uint? expectedVersion,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var entity = await FindOwnedAsync(id, cancellationToken);
        if (expectedVersion is not null && expectedVersion != entity.Version)
        {
            throw new PreconditionFailedException("The product changed since you read it.");
        }

        entity.Rename(request.Name);
        entity.ChangePrice(request.Price);
        repository.Update(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ProductMapper.ToResponse(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await FindOwnedAsync(id, cancellationToken);
        repository.Delete(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Another user's product is reported as not found, so its existence is not revealed.</summary>
    private async Task<Product> FindOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await repository.GetByIdAsync(id, cancellationToken);
        if (entity is null || entity.CreatedBy != currentUser.Id)
        {
            throw new NotFoundException("Product not found.");
        }

        return entity;
    }
}
