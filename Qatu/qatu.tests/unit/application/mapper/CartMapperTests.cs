using qatu.application.mapper;
using Qatu.Domain.Entities;

namespace qatu.tests.unit.application.mapper;

public class CartMapperTests
{
    private readonly CartMapper _mapper = new();

    [Fact]
    public void ToResponseDto_MapsIdItemsAndTotal()
    {
        var cart = NewCart(NewItem(10m, 25m, quantity: 2), NewItem(20m, 0m, quantity: 1));

        var result = _mapper.ToResponseDto(cart);

        Assert.Equal(cart.Id, result.Id);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(45m, result.Total); // 12.50 * 2 + 20.00
    }

    [Fact]
    public void ToResponseDto_WhenCartIsEmpty_ReturnsZeroTotalAndNoItems()
    {
        var result = _mapper.ToResponseDto(NewCart());

        Assert.Empty(result.Items);
        Assert.Equal(0m, result.Total);
    }

    [Fact]
    public void ToItemResponseDto_MapsProductDataAndCalculatedAmounts()
    {
        var item = NewItem(10m, 25m, quantity: 3, stock: 5);
        item.Product.ImageUrl = "https://img/p.png";

        var result = _mapper.ToItemResponseDto(item);

        Assert.Equal(item.Id, result.Id);
        Assert.Equal(item.ProductId, result.ProductId);
        Assert.Equal("Product", result.ProductName);
        Assert.Equal("https://img/p.png", result.ImageUrl);
        Assert.Equal(3, result.Quantity);
        Assert.Equal(12.50m, result.UnitPrice);
        Assert.Equal(37.50m, result.Subtotal);
        Assert.True(result.IsAvailable);
        Assert.True(result.HasSufficientStock);
    }

    [Fact]
    public void ToItemResponseDto_WhenQuantityExceedsStock_IsAvailableButInsufficient()
    {
        var result = _mapper.ToItemResponseDto(NewItem(10m, 25m, quantity: 6, stock: 5));

        Assert.True(result.IsAvailable);
        Assert.False(result.HasSufficientStock);
    }

    [Fact]
    public void ToItemResponseDto_WhenProductHasNoStock_IsNotAvailable()
    {
        var result = _mapper.ToItemResponseDto(NewItem(10m, 25m, quantity: 1, stock: 0));

        Assert.False(result.IsAvailable);
        Assert.False(result.HasSufficientStock);
    }

    [Fact]
    public void ToItemResponseDto_WhenProductIsDeleted_IsNotAvailable()
    {
        var item = NewItem(10m, 25m, quantity: 1, stock: 5);
        item.Product.Deleted = true;

        var result = _mapper.ToItemResponseDto(item);

        Assert.False(result.IsAvailable);
        Assert.False(result.HasSufficientStock);
    }

    [Fact]
    public void ToItemResponseDto_WithNullImageUrl_KeepsItNull()
    {
        Assert.Null(_mapper.ToItemResponseDto(NewItem(10m, 25m, 1)).ImageUrl);
    }

    private static Cart NewCart(params CartItem[] items) => new()
    {
        Id = Guid.NewGuid(),
        Items = items.ToList()
    };

    private static CartItem NewItem(decimal cost, decimal markup, int quantity, int stock = 100)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            ProductCode = Guid.NewGuid().ToString(),
            ProductName = "Product",
            CostPrice = cost,
            MarkupPercentage = markup,
            InStock = stock,
            Description = "description test"
        };
        return new CartItem
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            Product = product,
            Quantity = quantity
        };
    }
}