using Qatu.Domain.Enums;

namespace qatu.application.dto;

/// <summary>
/// Describes the generated order and its final purchase total.
/// </summary>
public class OrderResponseDto
{
    public Guid Id { get; set; }
    public ICollection<OrderItemResponseDto> Items { get; set; } = new List<OrderItemResponseDto>();
    public decimal Total { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public OrderStatus Status { get; set; }
}
