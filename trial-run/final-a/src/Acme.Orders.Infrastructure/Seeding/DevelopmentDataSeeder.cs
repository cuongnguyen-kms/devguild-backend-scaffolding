using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Seeding;

public sealed class DevelopmentDataSeeder(AppDbContext db) : IDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price)[] Samples =
    [
        ("PEN-BLUE", "Blue pen", 1.20m),
        ("NOTE-A5", "A5 notebook", 3.50m),
        ("TAPE-CLR", "Clear tape", 2.00m),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var (sku, name, price) in Samples)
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
