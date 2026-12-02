using Qatu.Domain.Entities;

namespace qatu.domain.repository;

/// <summary>
/// Persists generated customer orders and their historical items.
/// </summary>
public interface IOrderRepository
{
    /// <summary>
    /// Creates a confirmed order for the given cart while updating current inventory and cart state atomically.
    /// </summary>
    /// <param name="cart">The owned cart to convert into an order.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The persisted order with its order items.</returns>
    Task<QatuOrder> GenerateAsync(Cart cart, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves pending state changes after the order has been assembled in the current scope.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
