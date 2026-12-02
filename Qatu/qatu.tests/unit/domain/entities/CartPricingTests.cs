using Qatu.Domain.Entities;

namespace qatu.tests.unit.domain.entities;

public class CartPricingTests
{
    [Theory]
    [InlineData(100, 25, 125)]
    [InlineData(100, 0, 100)]
    [InlineData(20, 10, 22)]
    public void CalculateSalePrice_AppliesMarkupToCost(decimal cost, decimal markup, decimal expected)
    {
        var product = CreateProduct(cost, markup);

        Assert.Equal(expected, product.CalculateSalePrice());
    }

    [Fact]
    public void CalculateSalePrice_RoundsMidpointsAwayFromZero()
    {
        var product = CreateProduct(1m, 0.5m);

        Assert.Equal(1.01m, product.CalculateSalePrice());
    }

    [Fact]
    public void CalculateSubtotal_UsesRoundedUnitPriceAndQuantity()
    {
        var item = new CartItem { Product = CreateProduct(1m, 0.5m), Quantity = 3 };

        Assert.Equal(3.03m, item.CalculateSubtotal());
    }

    [Fact]
    public void CalculateSubtotal_WithoutLoadedProduct_Throws()
    {
        var item = new CartItem { Quantity = 1 };

        Assert.Throws<InvalidOperationException>(() => item.CalculateSubtotal());
    }

    [Fact]
    public void CalculateTotal_SumsAllItemSubtotals()
    {
        var cart = new Cart
        {
            Items = new List<CartItem>
            {
                new() { Product = CreateProduct(10m, 25m), Quantity = 3 },
                new() { Product = CreateProduct(20m, 10m), Quantity = 2 }
            }
        };

        Assert.Equal(81.50m, cart.CalculateTotal());
    }

    [Fact]
    public void CalculateTotal_ForEmptyCart_ReturnsZero()
    {
        Assert.Equal(0m, new Cart().CalculateTotal());
    }

    private static Product CreateProduct(decimal cost, decimal markup)
    {
        return new Product
        {
            ProductCode = "TEST-001", ProductName = "Test product",
            CostPrice = cost, MarkupPercentage = markup,
            Description = "description test"
        };
    }
}
