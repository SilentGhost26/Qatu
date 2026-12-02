using System.ComponentModel.DataAnnotations;

namespace qatu.application.dto;

/// <summary>
/// Specifies the product and quantity to add to the authenticated user's cart.
/// </summary>
public class AddCartItemDto
{
    public required Guid ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public required int Quantity { get; set; }
}