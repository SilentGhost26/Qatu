using qatu.application.dto;
using qatu.application.Exceptions;

namespace qatu.application.service;

/// <summary>
/// Defines quantity updates and amount recalculation for a user's cart.
/// </summary>
public interface ICartService
{
    /// <summary>
    /// Reads a page of items from the authenticated user's active cart.
    /// </summary>
    /// <param name="firebaseUid">The UID from the validated Firebase token.</param>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The maximum number of items in the page.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The cart and requested page, or an empty result when no active cart exists.</returns>
    /// <exception cref="InvalidStructureException">The pagination parameters are outside the supported range.</exception>
    Task<ActiveCartResponseDto> GetActiveCartAsync(
        string firebaseUid, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing item's quantity in an owned cart and returns the recalculated amounts.
    /// </summary>
    /// <param name="cartId">The identifier of the cart to update.</param>
    /// <param name="productId">The identifier of a product already in the cart.</param>
    /// <param name="quantity">The replacement quantity.</param>
    /// <param name="firebaseUid">The user's UID from the validated Firebase token.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated cart with item subtotals and the purchase total.</returns>
    /// <exception cref="NotFoundException">The owned cart or requested product is not available.</exception>
    /// <exception cref="InvalidStateException">The cart has already been confirmed as an order.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The quantity is not positive or exceeds available stock.</exception>
    Task<CartResponseDto> UpdateQuantityAsync(
        Guid cartId,
        Guid productId,
        int quantity,
        string firebaseUid,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a product to the user's active cart, creating the cart if none exists, and returns the updated cart.
    /// </summary>
    /// <param name="productId">The identifier of the product to add.</param>
    /// <param name="quantity">The quantity to add.</param>
    /// <param name="firebaseUid">The user's UID from the validated Firebase token.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated cart with item subtotals and the purchase total.</returns>
    /// <exception cref="NotFoundException">The product or the user is not available.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The quantity is not positive or exceeds available stock.</exception>
    Task<CartResponseDto> AddProductAsync(
        Guid productId,
        int quantity,
        string firebaseUid,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes a product from an owned cart and returns the recalculated cart.
    /// </summary>
    /// <param name="cartId">The identifier of the cart to update.</param>
    /// <param name="productId">The identifier of the product to remove.</param>
    /// <param name="firebaseUid">The user's UID from the validated Firebase token.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated cart with item subtotals and the purchase total.</returns>
    /// <exception cref="NotFoundException">The owned cart or the product in the cart is not available.</exception>
    /// <exception cref="InvalidStateException">The cart has already been confirmed as an order.</exception>
    Task<CartResponseDto> RemoveProductAsync(
        Guid cartId,
        Guid productId,
        string firebaseUid,
        CancellationToken cancellationToken = default);
}
