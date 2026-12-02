using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.domain.repository;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.application.service.impl;

/// <summary>
/// Validates the active cart and delegates order persistence to the infrastructure transaction boundary.
/// </summary>
/// <param name="cartRepository">The cart repository used to fetch the authenticated cart.</param>
/// <param name="orderRepository">The repository responsible for persisting orders with atomic inventory updates.</param>
/// <param name="orderMapper">The mapper that converts the persisted order into a client response.</param>
public class OrderServiceImpl(
    ICartRepository cartRepository,
    IOrderRepository orderRepository,
    OrderMapper orderMapper) : IOrderService
{
    public async Task<OrderResponseDto> GenerateOrderAsync(
        Guid cartId,
        string firebaseUid,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetByOwnerAsync(cartId, firebaseUid, cancellationToken);
        if (cart is null)
        {
            throw new NotFoundException("Cart not found.");
        }

        if (cart.Order is not null)
        {
            throw new InvalidStateException("This cart has already been converted into an order.");
        }

        if (cart.Items.Count == 0)
        {
            throw new InvalidStateException("The cart is empty.");
        }

        foreach (var item in cart.Items)
        {
            if (item.Product is null || item.Product.Deleted)
            {
                throw new NotFoundException("Product not found in cart.");
            }

            if (item.Quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(item.Quantity), "Quantity must be greater than zero.");
            }

            if (item.Quantity > item.Product.InStock)
            {
                throw new ArgumentOutOfRangeException(nameof(item.Quantity), "Quantity cannot exceed available stock.");
            }
        }

        var order = await orderRepository.GenerateAsync(cart, cancellationToken);
        return orderMapper.ToResponseDto(order);
    }

}
