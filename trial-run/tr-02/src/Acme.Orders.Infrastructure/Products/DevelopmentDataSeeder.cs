using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Acme.Orders.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Products;

internal sealed class DevelopmentDataSeeder(AppDbContext db) : IDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price)[] Samples =
    [
        ("SEED-PEN", "Ballpoint pen", 1.50m),
        ("SEED-PAD", "Notepad", 3.20m),
        ("SEED-BAG", "Paper bag", 0.40m),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var (sku, name, price) in Samples)
        {
            var exists = await db.Set<Product>().AnyAsync(p => p.Sku == sku, cancellationToken);
            if (!exists)
            {
                await db.Set<Product>().AddAsync(Product.Create(sku, name, price), cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
