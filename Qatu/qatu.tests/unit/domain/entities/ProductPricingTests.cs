using Qatu.Domain.Entities;

namespace qatu.tests.unit.domain.entities;

public class ProductPricingTests
{
    [Theory]
    [InlineData(25, 20)]
    [InlineData(50, 33.33)]
    [InlineData(100, 50)]
    public void MarkupPercentage_WhenAssigned_CalculatesEquivalentProfitMargin(
        decimal markupPercentage,
        decimal expectedProfitMargin)
    {
        var product = CreateProduct();

        product.MarkupPercentage = markupPercentage;

        Assert.Equal(expectedProfitMargin, product.ProfitMarginPercentage);
    }

    [Fact]
    public void MarkupPercentage_WhenUpdated_RecalculatesProfitMargin()
    {
        var product = CreateProduct();
        product.MarkupPercentage = 25m;

        product.MarkupPercentage = 100m;

        Assert.Equal(50m, product.ProfitMarginPercentage);
    }

    [Theory]
    [InlineData(80, 25, 100)]
    [InlineData(19.99, 15, 22.99)]
    public void CalculateSalePrice_UsesMarkupAndRoundsToTwoDecimals(
        decimal costPrice,
        decimal markupPercentage,
        decimal expectedSalePrice)
    {
        var product = CreateProduct();
        product.CostPrice = costPrice;
        product.MarkupPercentage = markupPercentage;

        var result = product.CalculateSalePrice();

        Assert.Equal(expectedSalePrice, result);
    }

    private static Product CreateProduct()
    {
        return new Product
        {
            ProductCode = "TEST-001",
            ProductName = "Test product",
            Description = "Test description"
        };
    }
}
