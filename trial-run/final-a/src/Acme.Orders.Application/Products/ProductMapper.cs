using Acme.Orders.Domain.Products;
using Riok.Mapperly.Abstractions;

namespace Acme.Orders.Application.Products;

[Mapper]
public static partial class ProductMapper
{
    [MapperIgnoreSource(nameof(Product.CreatedBy))]
    [MapperIgnoreSource(nameof(Product.UpdatedBy))]
    public static partial ProductResponse ToResponse(Product entity);
}
