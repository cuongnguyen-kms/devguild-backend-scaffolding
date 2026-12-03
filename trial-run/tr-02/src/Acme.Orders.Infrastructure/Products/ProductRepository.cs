using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Products;

internal sealed class ProductRepository(AppDbContext db) : EfRepository<Product>(db), IProductRepository
{
    public async Task<PagedResult<Product>> SearchAsync(string owner, ListProductsRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var source = Db.Set<Product>().AsNoTracking().Where(p => p.CreatedBy == owner);
        if (!string.IsNullOrWhiteSpace(request.Sku))
        {
            var sku = request.Sku;
            source = source.Where(p => p.Sku == sku);
        }

        var total = await source.LongCountAsync(cancellationToken);
        var items = await Sort(source, request.Sort)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        return new PagedResult<Product>(items, request.Page, request.PageSize, total);
    }

    private static IOrderedQueryable<Product> Sort(IQueryable<Product> source, string? sort)
    {
        var descending = sort?.StartsWith('-') == true;
        var field = sort?.TrimStart('-').ToLowerInvariant();
        return (field, descending) switch
        {
            (ProductQueryFields.Sku, false) => source.OrderBy(p => p.Sku).ThenBy(p => p.Id),
            (ProductQueryFields.Sku, true) => source.OrderByDescending(p => p.Sku).ThenBy(p => p.Id),
            (ProductQueryFields.Name, false) => source.OrderBy(p => p.Name).ThenBy(p => p.Id),
            (ProductQueryFields.Name, true) => source.OrderByDescending(p => p.Name).ThenBy(p => p.Id),
            (ProductQueryFields.Price, false) => source.OrderBy(p => p.Price).ThenBy(p => p.Id),
            (ProductQueryFields.Price, true) => source.OrderByDescending(p => p.Price).ThenBy(p => p.Id),
            _ => source.OrderBy(p => p.Id),
        };
    }
}
