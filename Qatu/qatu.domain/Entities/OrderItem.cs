namespace Qatu.Domain.Entities;

/// <summary>
/// Represents a product quantity and the unit selling price recorded for an order.
/// </summary>
/// <remarks>
/// UnitPrice is the historical selling price per unit, independent of subsequent
/// catalog price changes. Recording that price belongs to the order confirmation use case.
/// </remarks>
public class OrderItem
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public QatuOrder Order { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
