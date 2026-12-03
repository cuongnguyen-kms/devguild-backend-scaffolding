using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Common;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductValidatorTests
{
    [Fact]
    public void Create_is_valid_for_a_complete_request()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("SKU-1", "Pen", 2m));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_reports_an_error_for_the_failing_field()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("", "Pen", 2m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
    }

    [Fact]
    public void List_rejects_a_page_size_above_the_maximum()
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(1, 101));

        Assert.Contains(result.Errors, e => e.PropertyName == "PageSize");
    }

    [Fact]
    public void List_rejects_an_unknown_sort_field()
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(1, 20, "unknown"));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sort");
    }

    [Theory]
    [InlineData("sku")]
    [InlineData("-price")]
    [InlineData("Name")]
    public void List_accepts_an_allow_listed_sort_field(string sort)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(1, 20, sort));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Product_rejects_a_negative_price()
    {
        Assert.Throws<DomainException>(() => Product.Create("SKU-1", "Pen", -0.01m));
    }
}
