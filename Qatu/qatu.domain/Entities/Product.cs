using Qatu.Domain.Enums;

namespace Qatu.Domain.Entities;

/// <summary>
/// Represents a catalog product, its available quantity, and pricing inputs.
/// </summary>
/// <remarks>
/// MarkupPercentage expresses the increase relative to cost:
/// selling price = cost price * (1 + markup percentage / 100).
/// ProfitMarginPercentage expresses profit relative to the selling price:
/// profit margin percentage = (selling price - cost price) / selling price * 100.
/// Both percentages describe the same price relationship from different bases
/// and must remain consistent. Sale prices are calculated using MarkupPercentage.
/// Percentages are stored as 25 for 25 percent, rather than 0.25.
/// </remarks>
public class Product : AuditableEntity
{
    private decimal _markupPercentage;

    public required string ProductCode { get; set; }
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; } = ProductCategory.General;
    public string? ImageUrl { get; set; }
    public decimal CostPrice { get; set; }
    public decimal MarkupPercentage
    {
        get => _markupPercentage;
        set
        {
            _markupPercentage = value;
            ProfitMarginPercentage = CalculateProfitMarginPercentage(value);
        }
    }

    public decimal ProfitMarginPercentage { get; private set; }
    public int InStock { get; set; }
    public required string Description { get; set; } 
    public ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    public Guid SalespersonId { get; set; }
    public QatuSalesperson Salesperson { get; set; } = null!;
    public ICollection<ProductImage> DetailImages { get; set; } = new List<ProductImage>();
    /// <summary>
    /// Calculates the sale price from cost plus markup.
    /// </summary>
    /// <returns>The sale price rounded to two decimal places, with midpoints rounded away from zero.</returns>
    public decimal CalculateSalePrice()
    {
        return decimal.Round(CostPrice * (1 + MarkupPercentage / 100m), 2, MidpointRounding.AwayFromZero);
    }

    private static decimal CalculateProfitMarginPercentage(decimal markupPercentage)
    {
        return decimal.Round(
            markupPercentage / (100m + markupPercentage) * 100m,
            2,
            MidpointRounding.AwayFromZero);
    }
}
