using Acme.Orders.Application.Products;
using Acme.Orders.Domain;
using Acme.Orders.Domain.Products;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductRulesTests
{
    [Fact]
    public void Create_sets_a_version_7_id()
    {
        var product = Product.Create("SKU-1", "Pen", 1m);

        Assert.Equal(7, product.Id.Version);
    }

    [Fact]
    public void ChangePrice_throws_when_price_is_negative()
    {
        var product = Product.Create("SKU-1", "Pen", 1m);

        Assert.Throws<DomainException>(() => product.ChangePrice(-0.01m));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public async Task List_validator_accepts_page_sizes_up_to_100(int pageSize, bool valid)
    {
        var result = await new ListProductsRequestValidator().ValidateAsync(new ListProductsRequest(PageSize: pageSize));

        Assert.Equal(valid, result.IsValid);
    }

    [Theory]
    [InlineData("password", false)]
    [InlineData("-sku", true)]
    [InlineData("name", true)]
    [InlineData(null, true)]
    public async Task List_validator_allows_only_listed_sort_fields(string? sort, bool valid)
    {
        var result = await new ListProductsRequestValidator().ValidateAsync(new ListProductsRequest(Sort: sort));

        Assert.Equal(valid, result.IsValid);
    }

    [Fact]
    public async Task Create_validator_reports_the_failing_field()
    {
        var result = await new CreateProductRequestValidator().ValidateAsync(new CreateProductRequest("", "Pen", 1m));

        Assert.Contains(result.Errors, e => e.PropertyName == "Sku");
    }
}
