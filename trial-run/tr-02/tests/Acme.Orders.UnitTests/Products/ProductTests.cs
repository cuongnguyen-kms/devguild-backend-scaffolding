using Acme.Orders.Domain.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductTests
{
    [Fact]
    public void Create_generates_a_version_7_id()
    {
        var product = Product.Create("SKU-1", "Pen", 1m);

        Assert.Equal(7, product.Id.Version);
    }

    [Fact]
    public void ChangePrice_rejects_a_negative_price()
    {
        var product = Product.Create("SKU-1", "Pen", 1m);

        Assert.Throws<DomainException>(() => product.ChangePrice(-0.01m));
    }

    [Fact]
    public void Create_accepts_a_price_of_zero()
    {
        var product = Product.Create("SKU-1", "Pen", 0m);

        Assert.Equal(0m, product.Price);
    }
}
