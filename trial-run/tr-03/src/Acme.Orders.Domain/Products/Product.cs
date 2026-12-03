using Acme.Orders.Domain.Common;

namespace Acme.Orders.Domain.Products;

public sealed class Product : BaseEntity
{
    private Product()
    {
    }

    public string Sku { get; private set; } = default!;

    public string Name { get; private set; } = default!;

    public decimal Price { get; private set; }

    public static Product Create(string sku, string name, decimal price)
    {
        var product = new Product { Sku = sku, Name = name };
        product.ChangePrice(price);
        return product;
    }

    public void Rename(string name) => Name = name;

    public void ChangePrice(decimal price)
    {
        if (price < 0)
        {
            throw new DomainException("Price must not be negative.");
        }

        Price = price;
    }
}
