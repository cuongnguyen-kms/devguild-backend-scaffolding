using Acme.Orders.Application.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductValidatorTests
{
    private readonly CreateProductRequestValidator _create = new();
    private readonly UpdateProductRequestValidator _update = new();
    private readonly ListProductsRequestValidator _list = new();

    [Fact]
    public void Create_is_valid_for_a_complete_request()
    {
        var result = _create.Validate(new CreateProductRequest("SKU-1", "Pen", 2m));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "Pen", 1, "Sku")]
    [InlineData("SKU-1", "", 1, "Name")]
    [InlineData("SKU-1", "Pen", -1, "Price")]
    public void Create_reports_the_failing_field(string sku, string name, int price, string field)
    {
        var result = _create.Validate(new CreateProductRequest(sku, name, price));

        Assert.Contains(result.Errors, e => e.PropertyName == field);
    }

    [Fact]
    public void Create_rejects_a_sku_longer_than_50_characters()
    {
        var result = _create.Validate(new CreateProductRequest(new string('x', 51), "Pen", 1m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
    }

    [Fact]
    public void Update_rejects_an_empty_name()
    {
        var result = _update.Validate(new UpdateProductRequest("", 1m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Name");
    }

    [Fact]
    public void List_accepts_the_defaults()
    {
        Assert.True(_list.Validate(new ListProductsRequest()).IsValid);
    }

    [Theory]
    [InlineData("price")]
    [InlineData("-price")]
    [InlineData("SKU")]
    public void List_accepts_allow_listed_sort_fields(string sort)
    {
        Assert.True(_list.Validate(new ListProductsRequest(Sort: sort)).IsValid);
    }

    [Fact]
    public void List_rejects_an_unknown_sort_field()
    {
        var result = _list.Validate(new ListProductsRequest(Sort: "password"));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sort");
    }

    [Theory]
    [InlineData(101)]
    [InlineData(0)]
    public void List_rejects_a_page_size_outside_1_to_100(int pageSize)
    {
        var result = _list.Validate(new ListProductsRequest(PageSize: pageSize));

        Assert.Contains(result.Errors, e => e.PropertyName == "PageSize");
    }
}
