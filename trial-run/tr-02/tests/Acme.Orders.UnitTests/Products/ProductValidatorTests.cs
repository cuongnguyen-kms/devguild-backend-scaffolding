using Acme.Orders.Application.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductValidatorTests
{
    [Fact]
    public void Create_request_is_valid_when_all_fields_are_set()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("SKU-1", "Pen", 2m));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_request_reports_each_failing_field()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("", "", -1m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
        Assert.Contains(result.Errors, e => e.PropertyName == "Price");
    }

    [Theory]
    [InlineData(101)]
    [InlineData(0)]
    public void List_request_rejects_a_page_size_outside_the_range(int pageSize)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(PageSize: pageSize));

        Assert.Contains(result.Errors, e => e.PropertyName == "PageSize");
    }

    [Fact]
    public void List_request_accepts_the_maximum_page_size()
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(PageSize: 100));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("password")]
    [InlineData("-password")]
    public void List_request_rejects_an_unknown_sort_field(string sort)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(Sort: sort));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sort");
    }

    [Theory]
    [InlineData("price")]
    [InlineData("-price")]
    [InlineData("SKU")]
    public void List_request_accepts_an_allow_listed_sort_field(string sort)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(Sort: sort));

        Assert.True(result.IsValid);
    }
}
