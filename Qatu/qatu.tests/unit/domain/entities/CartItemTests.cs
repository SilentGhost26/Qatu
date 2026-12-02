using Qatu.Domain.Entities;

namespace qatu.tests.unit.domain.entities;

public class CartItemTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(10)]
    public void UpdateQuantity_WithinAvailableStock_UpdatesQuantity(int quantity)
    {
        var item = CreateItem();

        item.UpdateQuantity(quantity);

        Assert.Equal(quantity, item.Quantity);
        Assert.Equal(10, item.Product.InStock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public void UpdateQuantity_OutsideAllowedRange_ThrowsWithoutChangingQuantity(int quantity)
    {
        var item = CreateItem();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => item.UpdateQuantity(quantity));

        Assert.Equal("quantity", exception.ParamName);
        Assert.Equal(2, item.Quantity);
    }

    [Fact]
    public void UpdateQuantity_WhenProductIsOutOfStock_RejectsPositiveQuantity()
    {
        var item = CreateItem();
        item.Product.InStock = 0;

        Assert.Throws<ArgumentOutOfRangeException>(() => item.UpdateQuantity(1));

        Assert.Equal(2, item.Quantity);
    }

    [Fact]
    public void UpdateQuantity_WhenStockChanges_UsesCurrentAvailableStock()
    {
        var item = CreateItem();
        item.UpdateQuantity(5);
        item.Product.InStock = 3;

        Assert.Throws<ArgumentOutOfRangeException>(() => item.UpdateQuantity(4));
        item.UpdateQuantity(3);

        Assert.Equal(3, item.Quantity);
    }

    [Fact]
    public void UpdateQuantity_WithoutLoadedProduct_ThrowsWithoutChangingQuantity()
    {
        var item = new CartItem { Quantity = 2 };

        Assert.Throws<InvalidOperationException>(() => item.UpdateQuantity(1));

        Assert.Equal(2, item.Quantity);
    }

    [Theory]
    [InlineData(false, 1, true)]
    [InlineData(false, 0, false)]
    [InlineData(false, -1, false)]
    [InlineData(true, 5, false)]
    public void IsAvailable_RequiresAnActiveProductWithPositiveStock(bool deleted, int stock, bool expected)
    {
        var item = CreateItem();
        item.Product.Deleted = deleted;
        item.Product.InStock = stock;

        Assert.Equal(expected, item.IsAvailable());
    }

    [Fact]
    public void IsAvailable_WithoutLoadedProduct_ReturnsFalse()
    {
        Assert.False(new CartItem().IsAvailable());
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void HasSufficientStock_RequiresPositiveQuantityWithinStock(int quantity, bool expected)
    {
        var item = CreateItem();
        item.Quantity = quantity;

        Assert.Equal(expected, item.HasSufficientStock());
    }

    [Fact]
    public void HasSufficientStock_ForDeletedProduct_ReturnsFalseEvenWhenStockIsEnough()
    {
        var item = CreateItem();
        item.Product.Deleted = true;

        Assert.False(item.HasSufficientStock());
    }

    [Fact]
    public void HasSufficientStock_WithoutLoadedProduct_ReturnsFalse()
    {
        Assert.False(new CartItem { Quantity = 1 }.HasSufficientStock());
    }

    [Fact]
    public void HasSufficientStock_AfterStockDropsBelowQuantity_ReturnsFalse()
    {
        var item = CreateItem();
        item.Quantity = 5;
        item.Product.InStock = 4;

        Assert.False(item.HasSufficientStock());
    }

    private static CartItem CreateItem()
    {
        return new CartItem
        {
            Quantity = 2,
            Product = new Product
            {
                ProductCode = "TEST-001",
                ProductName = "Test product",
                InStock = 10,
                Description = "description test"
            }
        };
    }
}
