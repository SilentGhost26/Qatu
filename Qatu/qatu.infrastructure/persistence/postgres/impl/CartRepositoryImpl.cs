using Microsoft.EntityFrameworkCore;
using Npgsql;
using qatu.application.Exceptions;
using Qatu.Domain.Entities;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.persistence.postgres.impl;

/// <summary>
/// Loads owned carts and persists their item changes through Entity Framework.
/// </summary>
/// <param name="dbContext">The context shared by repositories within the request.</param>
public class CartRepositoryImpl(QatuDbContext dbContext) : ICartRepository
{
    /// <summary>
    /// Gets an active cart owned by an active user, including the data needed for quantity updates.
    /// </summary>
    /// <param name="cartId">The identifier of the cart.</param>
    /// <param name="firebaseUid">The owner's UID from the validated Firebase token.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The matching cart, or null if it does not exist or belongs to another user.</returns>
    public Task<Cart?> GetByOwnerAsync(
        Guid cartId,
        string firebaseUid,
        CancellationToken cancellationToken = default)
    {
        return dbContext.Carts
            .Include(cart => cart.Owner)
            .Include(cart => cart.Order)
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(cart =>
                cart.Id == cartId &&
                !cart.Deleted &&
                !cart.Owner.Deleted &&
                cart.Owner.FirebaseUid == firebaseUid,
                cancellationToken);
    }

    /// <summary>
    /// Persists pending changes in the current context.
    /// </summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task that completes when the changes have been saved.</returns>
    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "IX_Carts_ActiveOwnerId"
        })
        {
            throw new InvalidStateException("An active cart already exists. Retry the request.");
        }
    }

    /// <inheritdoc />
    public Task<Guid?> GetOwnerIdAsync(string firebaseUid, CancellationToken cancellationToken = default)
    {
        return dbContext.Users
            .Where(user => user.FirebaseUid == firebaseUid && !user.Deleted)
            .Select(user => (Guid?)user.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<Cart?> GetActiveByOwnerAsync(string firebaseUid, CancellationToken cancellationToken = default)
    {
        return dbContext.Carts
            .Include(cart => cart.Owner)
            .Include(cart => cart.Order)
            .Include(cart => cart.Items)
                .ThenInclude(item => item.Product)
            .Where(cart =>
                !cart.Deleted &&
                !cart.IsCheckedOut &&
                cart.Order == null &&
                !cart.Owner.Deleted &&
                cart.Owner.FirebaseUid == firebaseUid)
            .OrderByDescending(cart => cart.CreatedOn)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<Product?> GetProductAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        return dbContext.Products
            .FirstOrDefaultAsync(product => product.Id == productId && !product.Deleted, cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        await dbContext.Carts.AddAsync(cart, cancellationToken);
    }

    /// <summary>
    /// Marks a cart item for deletion in the current context.
    /// </summary>
    /// <param name="item">The cart item to remove.</param>
    public void RemoveItem(CartItem item)
    {
        dbContext.CartItems.Remove(item);
    }
}
