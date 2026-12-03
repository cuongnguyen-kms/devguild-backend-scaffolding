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
    };

    public async Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!ProductSortFields.TryParse(request.Sort, out var field, out var descending))
        {
            throw new ArgumentException("Unknown sort field.", nameof(request));
        }

        var query = Db.Set<Product>().AsNoTracking().Where(p => p.CreatedBy == owner);
        if (!string.IsNullOrEmpty(request.Sku))
        {
            query = query.Where(p => p.Sku == request.Sku);
        }

        var total = await query.LongCountAsync(cancellationToken);

        IOrderedQueryable<Product> ordered;
        if (field.Length == 0)
        {
            ordered = query.OrderBy(p => p.Id);
        }
        else
        {
            var key = SortFields[field];
            ordered = (descending ? query.OrderByDescending(key) : query.OrderBy(key)).ThenBy(p => p.Id);
        }

        var items = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Product>(items, request.Page, request.PageSize, total);
    }
}
