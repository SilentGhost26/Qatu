namespace qatu.application.dto;

/// <summary>
/// Describes a historical product line recorded in a generated order.
/// </summary>
public class OrderItemResponseDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
}
