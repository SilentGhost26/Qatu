using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;

/// <summary>
/// Maps persisted orders into API response payloads.
/// </summary>
public class OrderMapper
{
    /// <summary>
    /// Builds the order payload containing item details, total, and creation metadata.
    /// </summary>
    /// <param name="order">The persisted order with its historical item lines loaded.</param>
    /// <returns>The order details for the client.</returns>
    public OrderResponseDto ToResponseDto(QatuOrder order)
    {
        var items = order.Items.Select(item => new OrderItemResponseDto
        {
            Id = item.Id,
            ProductId = item.ProductId,
            Quantity = item.Quantity,
            UnitPrice = item.UnitPrice,
            Subtotal = item.UnitPrice * item.Quantity
        }).ToList();

        return new OrderResponseDto
        {
            Id = order.Id,
            Items = items,
            Total = order.Total,
            CreatedOn = order.CreatedOn,
            Status = order.Status
        };
    }
}
