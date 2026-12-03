using Acme.Orders.Application.Products;

namespace Acme.Orders.UnitTests.Products;

public class ProductValidatorTests
{
    [Fact]
    public void Create_request_is_valid_when_all_fields_are_set()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest("SKU-1", "Pen", 2m));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Pen", 2, "Sku")]
    [InlineData("SKU-1", "", 2, "Name")]
    [InlineData("SKU-1", "Pen", -1, "Price")]
    public void Create_request_is_invalid_when_a_field_breaks_a_rule(string sku, string name, int price, string field)
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest(sku, name, price));

        Assert.Contains(result.Errors, e => e.PropertyName == field);
    }

    [Fact]
    public void Create_request_is_invalid_when_the_sku_is_longer_than_50_characters()
    {
        var result = new CreateProductRequestValidator().Validate(new CreateProductRequest(new string('x', 51), "Pen", 2m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
    }

    [Fact]
    public void Update_request_is_invalid_when_the_price_is_negative()
    {
        var result = new UpdateProductRequestValidator().Validate(new UpdateProductRequest("Pen", -0.01m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Price");
    }

    [Theory]
    [InlineData(1, 20, null, true)]
    [InlineData(1, 100, "-price", true)]
    [InlineData(1, 100, "sku", true)]
    [InlineData(1, 101, null, false)]
    [InlineData(0, 20, null, false)]
    [InlineData(1, 20, "password", false)]
    [InlineData(1, 20, "-createdBy", false)]
    public void List_request_follows_the_paging_and_sort_limits(int page, int pageSize, string? sort, bool expected)
    {
        var result = new ListProductsRequestValidator().Validate(new ListProductsRequest(page, pageSize, sort));

        Assert.Equal(expected, result.IsValid);
    }
}
