namespace qatu.application.dto;

/// <summary>
/// Describes the active cart with a page of its items and the full cart total.
/// </summary>
public class ActiveCartResponseDto
{
    public Guid? Id { get; init; }
    public required PagedResponse<CartItemResponseDto> Items { get; init; }
    public decimal Total { get; init; }
}
