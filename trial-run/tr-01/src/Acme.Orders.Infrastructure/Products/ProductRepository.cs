using System.Linq.Expressions;
using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Products;

internal sealed class ProductRepository(AppDbContext db) : EfRepository<Product>(db), IProductRepository
{
    private static readonly Dictionary<string, Expression<Func<Product, object>>> SortFields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["sku"] = p => p.Sku,
        ["name"] = p => p.Name,
        ["price"] = p => p.Price,
        ["createdAt"] = p => p.CreatedAt,
    };

    public Task<PagedResult<Product>> SearchAsync(PagedQuery query, string? sku, string ownerId, CancellationToken cancellationToken)
    {
        IQueryable<Product> source = Set.AsNoTracking().Where(p => p.CreatedBy == ownerId);
        if (!string.IsNullOrWhiteSpace(sku))
        {
            source = source.Where(p => p.Sku == sku);
        }

        return ListCoreAsync(source, query, cancellationToken);
    }

    protected override IOrderedQueryable<Product> ApplySort(IQueryable<Product> source, string? sort)
    {
        var field = ProductSortFields.FieldOf(sort);
        if (field is null || !SortFields.TryGetValue(field, out var key))
        {
            return source.OrderBy(p => p.Id);
        }

        var ordered = ProductSortFields.IsDescending(sort) ? source.OrderByDescending(key) : source.OrderBy(key);
        return ordered.ThenBy(p => p.Id);
    }
}
