using Moq;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service.impl;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class OrderServiceImplTests
{
    private const string FirebaseUid = "customer-uid";
    private readonly Mock<ICartRepository> _cartRepository = new();
    private readonly Mock<IOrderRepository> _orderRepository = new();
    private readonly OrderServiceImpl _service;

    public OrderServiceImplTests()
    {
        _service = new OrderServiceImpl(_cartRepository.Object, _orderRepository.Object, new OrderMapper());
    }

    [Fact]
    public async Task GenerateOrderAsync_WithValidCart_ReturnsPersistedOrder()
    {
        var cart = CreateCart();
        var order = CreateOrder(cart);
        _cartRepository.Setup(repository => repository.GetByOwnerAsync(cart.Id, FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);
        _orderRepository.Setup(repository => repository.GenerateAsync(cart, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var result = await _service.GenerateOrderAsync(cart.Id, FirebaseUid);

        Assert.Equal(order.Id, result.Id);
        Assert.Equal(OrderStatus.Pending, result.Status);
        Assert.Equal(56.50m, result.Total);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task GenerateOrderAsync_WithEmptyCart_ThrowsInvalidState()
    {
        var cart = CreateCart();
        cart.Items.Clear();
        _cartRepository.Setup(repository => repository.GetByOwnerAsync(cart.Id, FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(cart);

        await Assert.ThrowsAsync<InvalidStateException>(() =>
            _service.GenerateOrderAsync(cart.Id, FirebaseUid));

        _orderRepository.Verify(repository => repository.GenerateAsync(It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Never);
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
            ProductName = "Test Product",
            CostPrice = costPrice,
            MarkupPercentage = markup,
            InStock = 10,
            Description = "description"
        };

        return new CartItem
        {
            Id = Guid.NewGuid(),
            Cart = cart,
            CartId = cart.Id,
            ProductId = product.Id,
            Product = product,
            Quantity = quantity
        };
    }

    private static QatuOrder CreateOrder(Cart cart)
    {
        var order = new QatuOrder
        {
            Id = Guid.NewGuid(),
            CartId = cart.Id,
            Total = cart.CalculateTotal(),
            Status = OrderStatus.Pending,
            CreatedOn = DateTimeOffset.UtcNow,
            Items = new List<OrderItem>()
        };

        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                Order = order,
                ProductId = item.ProductId,
                Product = item.Product,
                Quantity = item.Quantity,
                UnitPrice = item.Product.CalculateSalePrice()
            });
        }

        return order;
    }
}
