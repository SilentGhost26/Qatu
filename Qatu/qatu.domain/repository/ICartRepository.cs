using Qatu.Domain.Entities;

namespace qatu.domain.repository;

/// <summary>
/// Provides access to carts owned by a Firebase-authenticated user.
/// </summary>
public interface ICartRepository
{
    /// <summary>
    /// Gets an active cart belonging to an active user, including its items, products, and associated order.
    /// </summary>
    /// <param name="cartId">The identifier of the cart.</param>
    /// <param name="firebaseUid">The owner's UID from the validated Firebase token.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The matching cart, or null if it does not exist or belongs to another user.</returns>
    Task<Cart?> GetByOwnerAsync(Guid cartId, string firebaseUid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Persists pending changes to the retrieved cart and its items.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the changes have been saved.</returns>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the identifier of an active user from the Firebase UID.
    /// </summary>
    Task<Guid?> GetOwnerIdAsync(string firebaseUid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the user's most recent active cart (not deleted and without an order), including items and products.
    /// </summary>
    Task<Cart?> GetActiveByOwnerAsync(string firebaseUid, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a product that has not been deleted.
    /// </summary>
    Task<Product?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a new cart for insertion; it is persisted by <see cref="SaveChangesAsync"/>.
    /// </summary>
    Task AddAsync(Cart cart, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a cart item for deletion; it is removed from the database by <see cref="SaveChangesAsync"/>.
    /// </summary>
    /// <param name="item">The cart item to remove.</param>
    void RemoveItem(CartItem item);
}
