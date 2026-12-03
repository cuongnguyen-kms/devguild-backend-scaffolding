using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductValidatorTests
{
    [Fact]
    public void Create_request_with_empty_sku_is_invalid()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("", "Pen", 1m));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
    }

    [Fact]
    public void Create_request_with_valid_values_is_valid()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("SKU-1", "Pen", 1m));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0, 20, null, false)]
    [InlineData(1, 101, null, false)]
    [InlineData(1, 100, "price", true)]
    [InlineData(1, 20, "-name", true)]
    [InlineData(1, 20, "password", false)]
    public void List_request_is_checked_for_page_size_and_sort_field(int page, int pageSize, string? sort, bool expected)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(page, pageSize, sort, null));

        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void Product_rejects_a_negative_price()
    {
        Assert.Throws<DomainException>(() => Product.Create("SKU-1", "Pen", -0.01m));
    }

    [Fact]
    public void Product_can_be_renamed_and_repriced()
    {
        var product = Product.Create("SKU-1", "Pen", 1m);

        product.Rename("Pencil");
        product.ChangePrice(2m);

        Assert.Equal("Pencil", product.Name);
        Assert.Equal(2m, product.Price);
    }
}
