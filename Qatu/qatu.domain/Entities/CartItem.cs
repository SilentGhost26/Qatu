namespace Qatu.Domain.Entities;

/// <summary>
/// Associates a product with a cart and records its quantity.
/// </summary>
public class CartItem
{
    public Guid Id { get; set; }
    public Guid CartId { get; set; }
    public Cart Cart { get; set; } = null!;
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int Quantity { get; set; }
    public DateTimeOffset CreatedOn { get; set; }

    /// <summary>
    /// Checks whether the product is active and has units in stock.
    /// </summary>
    /// <returns>Whether the product is available for purchase.</returns>
    public bool IsAvailable()
    {
        return Product is { Deleted: false, InStock: > 0 };
    }

    /// <summary>
    /// Checks whether the current quantity can be fulfilled from available stock.
    /// </summary>
    /// <returns>Whether the product is available and can fulfill the requested quantity.</returns>
    public bool HasSufficientStock()
    {
        return IsAvailable() && Quantity > 0 && Quantity <= Product.InStock;
    }

    /// <summary>
    /// Updates the quantity within the associated product's available stock.
    /// </summary>
    /// <param name="quantity">The new quantity, greater than zero and no greater than available stock.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The quantity is zero, negative, or exceeds available stock.
    /// </exception>
    /// <exception cref="InvalidOperationException">The associated product has not been loaded.</exception>
    public void UpdateQuantity(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        if (Product is null)
        {
            throw new InvalidOperationException("Load the associated product before updating the quantity.");
        }

        if (quantity > Product.InStock)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity cannot exceed available stock.");
        }

        Quantity = quantity;
    }

    /// <summary>
    /// Calculates the subtotal using the product's rounded sale price and the current quantity.
    /// </summary>
    /// <returns>The sale amount for this cart item.</returns>
    /// <exception cref="InvalidOperationException">The associated product has not been loaded.</exception>
    public decimal CalculateSubtotal()
    {
        if (Product is null)
        {
            throw new InvalidOperationException("Load the associated product before calculating the subtotal.");
        }

        return Product.CalculateSalePrice() * Quantity;
    }
}
