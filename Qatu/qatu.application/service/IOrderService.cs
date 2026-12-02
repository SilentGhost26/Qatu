using qatu.application.dto;

namespace qatu.application.service;

/// <summary>
/// Defines the customer journey to generate an order from the active cart.
/// </summary>
public interface IOrderService
{
    /// <summary>
    /// Converts the current cart into a generated order while validating stock and clearing the cart.
    /// </summary>
    /// <param name="cartId">The identifier of the cart owned by the authenticated customer.</param>
    /// <param name="firebaseUid">The Firebase UID associated with the authenticated customer.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The generated order payload.</returns>
    Task<OrderResponseDto> GenerateOrderAsync(Guid cartId, string firebaseUid, CancellationToken cancellationToken = default);
}
