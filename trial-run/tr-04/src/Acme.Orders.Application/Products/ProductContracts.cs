using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using FluentValidation;
using Riok.Mapperly.Abstractions;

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
    public static readonly IReadOnlyList<string> Allowed = ["sku", "name", "price"];
}

public interface IProductRepository : IRepository<Product>
{
    Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken);
}

public interface IProductService
{
    Task<ProductResponse> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<PagedResult<ProductResponse>> ListAsync(ListProductsRequest request, CancellationToken cancellationToken);

    Task<ProductResponse> UpdateAsync(Guid id, UpdateProductRequest request, uint? expectedVersion, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}

[Mapper]
public static partial class ProductMapper
{
    [MapperIgnoreSource(nameof(Product.CreatedBy))]
    [MapperIgnoreSource(nameof(Product.UpdatedBy))]
    public static partial ProductResponse ToResponse(Product entity);
}

public sealed class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class ListProductsRequestValidator : AbstractValidator<ListProductsRequest>
{
    public ListProductsRequestValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Sku).MaximumLength(50);
        RuleFor(x => x.Sort)
            .Must(sort => sort is null || ProductSortFields.Allowed.Contains(sort.TrimStart('-'), StringComparer.OrdinalIgnoreCase))
            .WithMessage("Sort must be one of: sku, name, price (prefix with - for descending).");
    }
}
