using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;

/// <summary>
/// Maps carts to response data using the domain's calculated sale amounts.
/// </summary>
public class CartMapper
{
    /// <summary>
    /// Maps a cart and its items to response data.
    /// </summary>
    /// <param name="cart">The cart with its items and associated products loaded.</param>
    /// <returns>The cart response containing sale amounts calculated by the domain.</returns>
    public CartResponseDto ToResponseDto(Cart cart)
    {
        return new CartResponseDto
        {
            Id = cart.Id,
            Items = cart.Items.Select(ToItemResponseDto).ToList(),
            Total = cart.CalculateTotal()
        };
    }

    /// <summary>
    /// Maps a cart item with its current product details and availability.
    /// </summary>
    /// <param name="item">The cart item with its product loaded.</param>
    /// <returns>The item details, pricing, and stock status.</returns>
    public CartItemResponseDto ToItemResponseDto(CartItem item)
    {
        return new CartItemResponseDto
        {
            Id = item.Id,
            ProductId = item.ProductId,
            ProductName = item.Product.ProductName,
            ImageUrl = item.Product.ImageUrl,
            Quantity = item.Quantity,
            IsAvailable = item.IsAvailable(),
            HasSufficientStock = item.HasSufficientStock(),
            UnitPrice = item.Product.CalculateSalePrice(),
            Subtotal = item.CalculateSubtotal()
        };
    }
}
