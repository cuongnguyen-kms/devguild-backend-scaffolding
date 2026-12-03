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
        var query = Db.Set<Product>().AsNoTracking().Where(p => p.CreatedBy == owner);
        if (!string.IsNullOrWhiteSpace(request.Sku))
        {
            var sku = request.Sku;
            query = query.Where(p => p.Sku == sku);
        }

        var total = await query.CountAsync(cancellationToken);

        IOrderedQueryable<Product> ordered;
        if (string.IsNullOrWhiteSpace(request.Sort))
        {
            ordered = query.OrderBy(p => p.Id);
        }
        else
        {
            var descending = request.Sort.StartsWith('-');
            var field = request.Sort.TrimStart('-');
            if (!SortFields.TryGetValue(field, out var selector))
            {
                throw new ArgumentException($"Unknown sort field '{field}'.", nameof(request));
            }

            ordered = descending ? query.OrderByDescending(selector) : query.OrderBy(selector);
            ordered = ordered.ThenBy(p => p.Id);
        }

        var items = await ordered
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Product>(items, request.Page, request.PageSize, total);
    }
}
