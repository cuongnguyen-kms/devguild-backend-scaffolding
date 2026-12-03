using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Seeding;

internal sealed class DevelopmentDataSeeder(AppDbContext db) : IDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price)[] Products =
    [
        ("SKU-001", "Notebook A5", 3.50m),
        ("SKU-002", "Ballpoint pen", 1.20m),
        ("SKU-003", "Desk lamp", 24.90m),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var (sku, name, price) in Products)
        {
            if (await db.Set<Product>().AnyAsync(p => p.Sku == sku, cancellationToken))
            {
                continue;
            }

            var product = Product.Create(sku, name, price);
            product.CreatedBy = DevelopmentUsers.SeedOwnerId;
            await db.Set<Product>().AddAsync(product, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
