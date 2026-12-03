using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Common;
using Acme.Orders.Domain.Products;
using NSubstitute;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductServiceTests
{
    private const string UserId = "user-1";

    private readonly IProductRepository repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser currentUser = Substitute.For<ICurrentUser>();
    private readonly ProductService service;

    public ProductServiceTests()
    {
        currentUser.Id.Returns(UserId);
        service = new ProductService(repository, unitOfWork, currentUser);
    }

    [Fact]
    public async Task CreateAsync_returns_response_when_request_is_valid()
    {
        var result = await service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", 2m), CancellationToken.None);

        Assert.Equal("SKU-1", result.Sku);
        Assert.Equal(2m, result.Price);
        await repository.Received(1).AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_throws_domain_exception_when_price_is_negative()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", -1m), CancellationToken.None));

        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_returns_the_product_of_the_current_user()
    {
        var product = Owned("SKU-1");
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await service.GetAsync(product.Id, CancellationToken.None);

        Assert.Equal(product.Id, result.Id);
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_the_product_belongs_to_another_user()
    {
        var product = Owned("SKU-1", owner: "someone-else");
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(product.Id, CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_the_product_does_not_exist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_maps_the_page_of_the_current_user()
    {
        var request = new ListProductsRequest(Page: 2, PageSize: 10);
        repository.SearchAsync(UserId, request, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Product>([Owned("SKU-1")], 2, 10, 11));

        var result = await service.ListAsync(request, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(11, result.TotalCount);
        Assert.Equal(2, result.Page);
    }

    [Fact]
    public async Task UpdateAsync_changes_the_product_and_saves()
    {
        var product = Owned("SKU-1");
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await service.UpdateAsync(product.Id, new UpdateProductRequest("Pencil", 3m), null, CancellationToken.None);

        Assert.Equal("Pencil", result.Name);
        Assert.Equal(3m, result.Price);
        repository.Received(1).Update(product);
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_throws_precondition_failed_when_the_expected_version_differs()
    {
        var product = Owned("SKU-1");
        product.Version = 5;
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<PreconditionFailedException>(
            () => service.UpdateAsync(product.Id, new UpdateProductRequest("Pencil", 3m), 4u, CancellationToken.None));

        await unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_throws_domain_exception_when_price_is_negative()
    {
        var product = Owned("SKU-1");
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<DomainException>(
            () => service.UpdateAsync(product.Id, new UpdateProductRequest("Pencil", -3m), null, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_removes_the_product_and_saves()
    {
        var product = Owned("SKU-1");
        repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await service.DeleteAsync(product.Id, CancellationToken.None);

        repository.Received(1).Delete(product);
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_throws_not_found_when_the_product_does_not_exist()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(Guid.NewGuid(), CancellationToken.None));
    }

    private static Product Owned(string sku, string owner = UserId)
    {
        var product = Product.Create(sku, "Pen", 2m);
        product.CreatedBy = owner;
        return product;
    }
}
