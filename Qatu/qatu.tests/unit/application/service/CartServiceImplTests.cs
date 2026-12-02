using Moq;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service.impl;
using Qatu.Domain.Entities;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class CartServiceImplTests
{
    private const string FirebaseUid = "customer-uid";
    private readonly Mock<ICartRepository> _repository = new();
    private readonly CartServiceImpl _service;

    public CartServiceImplTests()
    {
        _service = new CartServiceImpl(_repository.Object, new CartMapper());
    }

    [Fact]
    public async Task UpdateQuantityAsync_WithValidQuantity_SavesAndRecalculatesAllAmounts()
    {
        var cart = CreateCart();
        var target = cart.Items.First();
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _repository.Setup(repository => repository.GetByOwnerAsync(cart.Id, FirebaseUid, token)).ReturnsAsync(cart);
        _repository.Setup(repository => repository.SaveChangesAsync(token)).Returns(Task.CompletedTask);

        var result = await _service.UpdateQuantityAsync(cart.Id, target.ProductId, 3, FirebaseUid, token);

        Assert.Equal(cart.Id, result.Id);
        Assert.Equal(3, target.Quantity);
        var updated = result.Items.Single(item => item.ProductId == target.ProductId);
        Assert.Equal(target.Id, updated.Id);
        Assert.Equal(3, updated.Quantity);
        Assert.Equal(12.50m, updated.UnitPrice);
        Assert.Equal(37.50m, updated.Subtotal);
        var unchanged = result.Items.Single(item => item.ProductId != target.ProductId);
        Assert.Equal(2, unchanged.Quantity);
        Assert.Equal(44m, unchanged.Subtotal);
        Assert.Equal(81.50m, result.Total);
        Assert.Equal(10, target.Product.InStock);
        _repository.Verify(repository => repository.SaveChangesAsync(token), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public async Task UpdateQuantityAsync_WithInvalidQuantity_DoesNotSave(int quantity)
    {
        var cart = CreateCart();
        SetupCart(cart);
        var item = cart.Items.First();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            _service.UpdateQuantityAsync(cart.Id, item.ProductId, quantity, FirebaseUid));

        Assert.Equal(1, item.Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenCartIsNotOwnedOrDoesNotExist_DoesNotSave()
    {
        var cartId = Guid.NewGuid();
        _repository.Setup(repository => repository.GetByOwnerAsync(cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Cart?)null);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateQuantityAsync(cartId, Guid.NewGuid(), 1, FirebaseUid));

        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenCartIsConfirmed_DoesNotModifyOrSave()
    {
        var cart = CreateCart();
        cart.Order = new QatuOrder { CartId = cart.Id };
        SetupCart(cart);
        var item = cart.Items.First();

        await Assert.ThrowsAsync<InvalidStateException>(() =>
            _service.UpdateQuantityAsync(cart.Id, item.ProductId, 3, FirebaseUid));

        Assert.Equal(1, item.Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenProductIsNotInCart_DoesNotSave()
    {
        var cart = CreateCart();
        SetupCart(cart);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateQuantityAsync(cart.Id, Guid.NewGuid(), 1, FirebaseUid));

        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenProductIsDeleted_DoesNotModifyOrSave()
    {
        var cart = CreateCart();
        SetupCart(cart);
        var item = cart.Items.First();
        item.Product.Deleted = true;

        await Assert.ThrowsAsync<NotFoundException>(() =>
            _service.UpdateQuantityAsync(cart.Id, item.ProductId, 3, FirebaseUid));

        Assert.Equal(1, item.Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantityAsync_WithFractionalPrice_UsesRoundedUnitPriceForTotals()
    {
        var cart = CreateCart();
        SetupCart(cart);
        var item = cart.Items.First();
        item.Product.CostPrice = 1m;
        item.Product.MarkupPercentage = 0.50m;

        var result = await _service.UpdateQuantityAsync(cart.Id, item.ProductId, 3, FirebaseUid);

        var updated = result.Items.Single(value => value.ProductId == item.ProductId);
        Assert.Equal(1.01m, updated.UnitPrice);
        Assert.Equal(3.03m, updated.Subtotal);
        Assert.Equal(47.03m, result.Total);
    }

    [Fact]
    public async Task UpdateQuantityAsync_WhenPersistenceFails_PropagatesFailure()
    {
        var cart = CreateCart();
        SetupCart(cart);
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Persistence failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.UpdateQuantityAsync(cart.Id, cart.Items.First().ProductId, 3, FirebaseUid));
    }

    private void SetupCart(Cart cart)
    {
        _repository.Setup(repository => repository.GetByOwnerAsync(cart.Id, FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
    }

    private void VerifyNotSaved()
    {
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, 2, true, true)]
    [InlineData(false, 1, true, false)]
    [InlineData(false, 0, false, false)]
    [InlineData(true, 10, false, false)]
    public async Task UpdateQuantityAsync_ReportsCurrentAvailabilityOfOtherItems(
        bool deleted, int stock, bool isAvailable, bool hasSufficientStock)
    {
        var cart = CreateCart();
        var updatedItem = cart.Items.First();
        var otherItem = cart.Items.Last();
        otherItem.Product.Deleted = deleted;
        otherItem.Product.InStock = stock;
        SetupCart(cart);

        var response = await _service.UpdateQuantityAsync(cart.Id, updatedItem.ProductId, 2, FirebaseUid);

        var item = Assert.Single(response.Items, item => item.Id == otherItem.Id);
        Assert.Equal(isAvailable, item.IsAvailable);
        Assert.Equal(hasSufficientStock, item.HasSufficientStock);
        Assert.Equal(2, item.Quantity);
    }

    [Fact]
    public async Task GetActiveCartAsync_WithEqualDates_UsesIdToKeepPagesInOrder()
    {
        var cart = CreateCart();
        var first = cart.Items.First();
        var second = cart.Items.Last();
        first.CreatedOn = second.CreatedOn = DateTimeOffset.UtcNow;
        first.Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        second.Id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _repository.Setup(repository => repository.GetActiveByOwnerAsync(FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        var firstPage = await _service.GetActiveCartAsync(FirebaseUid, 1, 1);
        var secondPage = await _service.GetActiveCartAsync(FirebaseUid, 2, 1);

        Assert.Equal(second.Id, Assert.Single(firstPage.Items.Items).Id);
        Assert.Equal(first.Id, Assert.Single(secondPage.Items.Items).Id);
        VerifyNotSaved();
    }

    private static Cart CreateCart()
    {
        var cart = new Cart { Id = Guid.NewGuid() };
        cart.Items.Add(CreateItem(cart, 10m, 25m, 1));
        cart.Items.Add(CreateItem(cart, 20m, 10m, 2));
        return cart;
    }

    private static CartItem CreateItem(Cart cart, decimal costPrice, decimal markup, int quantity)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            ProductCode = Guid.NewGuid().ToString(),
            ProductName = "Test product",
            CostPrice = costPrice,
            MarkupPercentage = markup,
            InStock = 10,
            Description = "description test"
        };
        return new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = cart.Id,
            Cart = cart,
            ProductId = product.Id,
            Product = product,
            Quantity = quantity
        };
    }
}
