using Acme.Orders.Application.Common;
using Acme.Orders.Application.Products;
using Acme.Orders.Domain.Common;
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

    private static Product OwnedBy(string owner, string sku = "SKU-1")
    {
        var product = Product.Create(sku, "Pen", 2m);
        product.CreatedBy = owner;
        return product;
    }

    [Fact]
    public async Task CreateAsync_returns_response_when_request_is_valid()
    {
        var result = await _service.CreateAsync(new CreateProductRequest("SKU-1", "Pen", 2m), CancellationToken.None);

        Assert.Equal("SKU-1", result.Sku);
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
    public async Task GetAsync_returns_the_product_of_the_current_user()
    {
        var product = OwnedBy("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await _service.GetAsync(product.Id, CancellationToken.None);

        Assert.Equal(product.Id, result.Id);
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_the_product_does_not_exist()
    {
        _repository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns((Product?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(Guid.NewGuid(), CancellationToken.None));
    }

    [Fact]
    public async Task GetAsync_throws_not_found_when_the_product_belongs_to_another_user()
    {
        var product = OwnedBy("someone-else");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(product.Id, CancellationToken.None));
    }

    [Fact]
    public async Task ListAsync_searches_with_the_current_user_as_owner()
    {
        var request = new ListProductsRequest(1, 20, "-price", null);
        _repository.SearchAsync("user-1", request, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Product>([OwnedBy("user-1")], 1, 20, 1));

        var result = await _service.ListAsync(request, CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task UpdateAsync_changes_name_and_price()
    {
        var product = OwnedBy("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        var result = await _service.UpdateAsync(product.Id, new UpdateProductRequest("Marker", 3m), null, CancellationToken.None);

        Assert.Equal("Marker", result.Name);
        Assert.Equal(3m, result.Price);
        _repository.Received(1).Update(product);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_throws_precondition_failed_when_the_version_differs()
    {
        var product = OwnedBy("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<PreconditionFailedException>(() =>
            _service.UpdateAsync(product.Id, new UpdateProductRequest("Marker", 3m), 99u, CancellationToken.None));
    }

    [Fact]
    public async Task UpdateAsync_throws_domain_exception_when_price_is_negative()
    {
        var product = OwnedBy("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<DomainException>(() =>
            _service.UpdateAsync(product.Id, new UpdateProductRequest("Marker", -3m), null, CancellationToken.None));
    }

    [Fact]
    public async Task DeleteAsync_removes_the_product_and_saves()
    {
        var product = OwnedBy("user-1");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await _service.DeleteAsync(product.Id, CancellationToken.None);

        _repository.Received(1).Delete(product);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_throws_not_found_for_another_users_product()
    {
        var product = OwnedBy("someone-else");
        _repository.GetByIdAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.DeleteAsync(product.Id, CancellationToken.None));

        _repository.DidNotReceive().Delete(Arg.Any<Product>());
    }
}
