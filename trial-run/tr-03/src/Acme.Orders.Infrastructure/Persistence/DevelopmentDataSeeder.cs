using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Persistence;

internal sealed class DevelopmentDataSeeder(AppDbContext db) : IDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price)[] Products =
    [
        ("SEED-PEN", "Ballpoint pen", 1.50m),
        ("SEED-PAD", "Notepad", 3.20m),
        ("SEED-TAPE", "Packing tape", 4.75m),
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
