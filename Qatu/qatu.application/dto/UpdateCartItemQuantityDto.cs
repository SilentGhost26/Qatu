using System.ComponentModel.DataAnnotations;

namespace qatu.application.dto;

/// <summary>
/// Specifies the replacement quantity for a product already in a cart.
/// </summary>
public class UpdateCartItemQuantityDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public required int Quantity { get; set; }
}
