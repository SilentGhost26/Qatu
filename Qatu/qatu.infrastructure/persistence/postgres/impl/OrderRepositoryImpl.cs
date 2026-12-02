using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.persistence.postgres.impl;

/// <summary>
/// Persists generated orders through a single EF transaction so stock and cart state remain consistent.
/// </summary>
/// <param name="dbContext">The database context shared by repositories in the current request.</param>
public class OrderRepositoryImpl(QatuDbContext dbContext) : IOrderRepository
{
    public async Task<QatuOrder> GenerateAsync(Cart cart, CancellationToken cancellationToken = default)
    {
        using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var productsById = new Dictionary<Guid, Product>();

        try
        {
            foreach (var item in cart.Items)
            {
                var product = item.Product ?? await dbContext.Products
                    .FirstOrDefaultAsync(candidate => candidate.Id == item.ProductId && !candidate.Deleted, cancellationToken);

                if (product is null || product.Deleted)
                {
                    throw new InvalidOperationException("The cart contains a product that is no longer available.");
                }

                productsById[item.ProductId] = product;
                item.Product = product;

                // Enforce inventory constraints at the persistence boundary before applying stock changes.
                if (item.Quantity > product.InStock)
                {
                    throw new InvalidOperationException("Quantity cannot exceed available stock.");
                }

                product.InStock -= item.Quantity;
            }

            var order = new QatuOrder
            {
                CartId = cart.Id,
                Total = cart.CalculateTotal(),
                Status = OrderStatus.Pending,
                Items = new List<OrderItem>()
            };

            foreach (var item in cart.Items)
            {
                var product = productsById[item.ProductId];
                var orderItem = new OrderItem
                {
                    Order = order,
                    ProductId = item.ProductId,
                    Product = product,
                    Quantity = item.Quantity,
                    UnitPrice = product.CalculateSalePrice()
                };
                order.Items.Add(orderItem);
            }

            dbContext.Orders.Add(order);
            dbContext.CartItems.RemoveRange(cart.Items);
            cart.Items.Clear();
            cart.Order = order;
            cart.IsCheckedOut = true;

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return order;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.SaveChangesAsync(cancellationToken);
    }
}
