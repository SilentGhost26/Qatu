namespace Qatu.Domain.Entities;

/// <summary>
/// Represents a user's cart, its product items, and an optional associated order.
/// </summary>
public class Cart : AuditableEntity
{
    public Guid OwnerId { get; set; }
    public QatuUser Owner { get; set; } = null!;
    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
    public QatuOrder? Order { get; set; }
    public bool IsCheckedOut { get; set; }

    /// <summary>
    /// Calculates the purchase total from the loaded cart items and their products.
    /// </summary>
    /// <returns>The sum of item subtotals, or zero for an empty cart.</returns>
    /// <exception cref="InvalidOperationException">An item's associated product has not been loaded.</exception>
    public decimal CalculateTotal()
    {
        return Items.Sum(item => item.CalculateSubtotal());
    }

    /// <summary>
    /// Adds a product to the cart, or increases its quantity if it is already present.
    /// </summary>
    /// <param name="product">The product to add.</param>
    /// <param name="quantity">The quantity to add, greater than zero.</param>
    /// <returns>The created or updated cart item.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// The quantity is not positive or the resulting quantity exceeds available stock.
    /// </exception>
    public CartItem AddProduct(Product product, int quantity)
    {
        if (quantity > 0)
        {
            var existingItem = Items.SingleOrDefault(item => item.ProductId == product.Id);

            if (existingItem != null)
            {
                existingItem.UpdateQuantity(existingItem.Quantity + quantity);
                return existingItem;
            }
            else
            {
                var newItem = new CartItem
                {
                    Cart = this,
                    ProductId = product.Id,
                    Product = product,
                };
                newItem.UpdateQuantity(quantity);
                Items.Add(newItem);
                return newItem;
            }
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }
    }

    /// <summary>
    /// Removes a product's item from the cart.
    /// </summary>
    /// <param name="productId">The identifier of the product to remove.</param>
    /// <returns>The removed cart item, or null if the product is not in the cart.</returns>
    public CartItem? RemoveProduct(Guid productId)
    {
        var item = Items.SingleOrDefault(value => value.ProductId == productId);
        if (item is null) return null;

        Items.Remove(item);
        return item;
    }
}
