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
        [ProductSortFields.Sku] = p => p.Sku,
        [ProductSortFields.Name] = p => p.Name,
        [ProductSortFields.Price] = p => p.Price,
    };

    public async Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken)
    {
        var query = Db.Set<Product>().AsNoTracking().Where(p => p.CreatedBy == owner);
        if (!string.IsNullOrEmpty(request.Sku))
        {
            query = query.Where(p => p.Sku == request.Sku);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var ordered = OrderBySortField(query, request.Sort);
        var items = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Product>(items, request.Page, request.PageSize, total);
    }

    private static IOrderedQueryable<Product> OrderBySortField(IQueryable<Product> query, string? sort)
    {
        if (string.IsNullOrEmpty(sort))
        {
            return query.OrderBy(p => p.Id);
        }

        var descending = sort.StartsWith('-');
        var field = descending ? sort[1..] : sort;
        if (!SortFields.TryGetValue(field, out var selector))
        {
            throw new ArgumentException($"Unknown sort field '{field}'.", nameof(sort));
        }

        var ordered = descending ? query.OrderByDescending(selector) : query.OrderBy(selector);
        return ordered.ThenBy(p => p.Id);
    }
}
