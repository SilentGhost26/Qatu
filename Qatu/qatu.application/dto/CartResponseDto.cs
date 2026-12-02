namespace qatu.application.dto;

/// <summary>
/// Describes a cart and its calculated total after a quantity update.
/// </summary>
public class CartResponseDto
{
    public Guid Id { get; set; }
    public ICollection<CartItemResponseDto> Items { get; set; } = new List<CartItemResponseDto>();
    public decimal Total { get; set; }
}
