namespace qatu.application.dto;

/// <summary>
/// Describes a cart item with its current quantity and calculated sale amounts.
/// </summary>
public class CartItemResponseDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public int Quantity { get; set; }
    public bool IsAvailable { get; set; }
    public bool HasSufficientStock { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Subtotal { get; set; }
}
