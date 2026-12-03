using Acme.Orders.Application.Common;
using Acme.Orders.Domain.Products;
using Microsoft.EntityFrameworkCore;

namespace Acme.Orders.Infrastructure.Persistence;

/// <summary>Seeds development data. It checks each row by its natural key, so running it twice changes nothing.</summary>
internal sealed class DevelopmentDataSeeder(AppDbContext db) : IDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price)[] Products =
    [
        ("SEED-PEN", "Ballpoint pen", 1.20m),
        ("SEED-NOTEBOOK", "Notebook A5", 3.50m),
    ];

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        foreach (var (sku, name, price) in Products)
        {
            if (!await db.Set<Product>().AnyAsync(p => p.Sku == sku, cancellationToken))
            {
                await db.Set<Product>().AddAsync(Product.Create(sku, name, price), cancellationToken);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
