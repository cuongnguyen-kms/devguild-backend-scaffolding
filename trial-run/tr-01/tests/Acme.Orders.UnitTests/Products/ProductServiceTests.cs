using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain;
using Acme.Orders.Domain.Products;
using NSubstitute;

namespace Acme.Orders.UnitTests.Products;

public sealed class ProductServiceTests
{
    private readonly IProductRepository _repository = Substitute.For<IProductRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly ProductService _service;

    public ProductServiceTests()
    {
        _currentUser.Id.Returns("user-1");
        _service = new ProductService(_repository, _unitOfWork, _currentUser);
    }

    [Fact]
    public async Task CreateAsync_returns_response_and_saves_when_request_is_valid()
    {
        var result = await _service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", 2m), CancellationToken.None);

        Assert.Equal("SKU-1", result.Sku);
        Assert.Equal("Pen", result.Name);
        Assert.Equal(2m, result.Price);
        await _repository.Received(1).AddAsync(Arg.Any<Product>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_throws_domain_exception_when_price_is_negative()
    {
        await Assert.ThrowsAsync<DomainException>(() =>
            _service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", -1m), CancellationToken.None));
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_returns_product_of_the_current_user()
    {
        var product = OwnedProduct("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await _service.GetAsync(product.Id, CancellationToken.None);

        Assert.Equal(product.Id, result.Id);
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_product_does_not_exist()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_product_belongs_to_another_user()
    {
        var product = OwnedProduct("someone-else");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(product.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_asks_the_repository_for_the_current_users_products()
    {
        var items = new List<Product> { OwnedProduct("user-1") };
        _repository.SearchAsync(Arg.Any<PagedQuery>(), "SKU-1", "user-1", Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Product>(items, 1, 20, 1));

        var result = await _service.ListAsync(new ListProductsRequest(Sku: "SKU-1"), CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task UpdateAsync_changes_name_and_price_and_saves()
    {
        var product = OwnedProduct("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await _service.UpdateAsync(product.Id, new UpdateProductRequest("Marker", 5m), null, CancellationToken.None);

        Assert.Equal("Marker", result.Name);
        Assert.Equal(5m, result.Price);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_throws_precondition_failed_when_version_does_not_match()
    {
        var product = OwnedProduct("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<PreconditionFailedException>(() =>
            _service.UpdateAsync(product.Id, new UpdateProductRequest("Marker", 5m), 99u, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_removes_the_product_and_saves()
    {
        var product = OwnedProduct("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await _service.DeleteAsync(product.Id, CancellationToken.None);

        _repository.Received(1).Delete(product);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static Product OwnedProduct(string owner)
    {
        var product = Product.Create("SKU-1", "Pen", 2m);
        product.CreatedBy = owner;
        return product;
    }
}
