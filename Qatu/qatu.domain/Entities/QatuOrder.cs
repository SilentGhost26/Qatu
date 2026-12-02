using Qatu.Domain.Enums;

namespace Qatu.Domain.Entities;

/// <summary>
/// Represents an order associated with a cart and its historical product items.
/// </summary>
public class QatuOrder : AuditableEntity
{
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;
    public decimal Total { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
