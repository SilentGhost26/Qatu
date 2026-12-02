using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.domain.repository;
using Qatu.Domain.Entities;

namespace qatu.application.service.impl;

/// <summary>
/// Coordinates quantity updates and persistence for owned carts.
/// </summary>
/// <param name="cartRepository">The repository used to retrieve and save the user's cart.</param>
/// <param name="cartMapper">The mapper used to build the updated cart response.</param>
public class CartServiceImpl(ICartRepository cartRepository, CartMapper cartMapper) : ICartService
{
    private const int MaxPageSize = 100;

    /// <inheritdoc />
    public async Task<ActiveCartResponseDto> GetActiveCartAsync(
        string firebaseUid, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            throw new InvalidStructureException("PageNumber must be greater than or equal to 1.");

        if (pageSize is < 1 or > MaxPageSize)
            throw new InvalidStructureException($"PageSize must be between 1 and {MaxPageSize}.");

        var cart = await cartRepository.GetActiveByOwnerAsync(firebaseUid, cancellationToken);
        var totalItems = cart?.Items.Count ?? 0;
        var offset = (int)Math.Min((long)(pageNumber - 1) * pageSize, totalItems);
        var items = cart?.Items.OrderBy(item => item.CreatedOn)
            .ThenBy(item => item.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(cartMapper.ToItemResponseDto)
            .ToList() ?? [];

        return new ActiveCartResponseDto
        {
            Id = cart?.Id,
            Total = cart?.CalculateTotal() ?? 0m,
            Items = new PagedResponse<CartItemResponseDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling((double)totalItems / pageSize)
            }
        };
    }

    /// <inheritdoc />
    public async Task<CartResponseDto> UpdateQuantityAsync(
        Guid cartId,
        Guid productId,
        int quantity,
        string firebaseUid,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetByOwnerAsync(cartId, firebaseUid, cancellationToken);
        if (cart is null) throw new NotFoundException("Cart not found.");
        if (cart.Order is not null) throw new InvalidStateException("A confirmed cart cannot be modified.");

        var item = cart.Items.SingleOrDefault(item => item.ProductId == productId);
        if (item is null || item.Product.Deleted)
        {
            throw new NotFoundException("Product not found in cart.");
        }

        item.UpdateQuantity(quantity);
        var response = cartMapper.ToResponseDto(cart);
        await cartRepository.SaveChangesAsync(cancellationToken);
        return response;
    }
    
    /// <inheritdoc />
    public async Task<CartResponseDto> AddProductAsync(
        Guid productId,
        int quantity,
        string firebaseUid,
        CancellationToken cancellationToken = default)
    {
        var product = await cartRepository.GetProductAsync(productId, cancellationToken);
        if (product is null) throw new NotFoundException("Product not found.");

        var cart = await cartRepository.GetActiveByOwnerAsync(firebaseUid, cancellationToken);
        var isNew = cart is null;
        if (cart is null)
        {
            var ownerId = await cartRepository.GetOwnerIdAsync(firebaseUid, cancellationToken);
            if (ownerId is null) throw new NotFoundException("User not found.");
            cart = new Cart { OwnerId = ownerId.Value };
        }

        cart.AddProduct(product, quantity);

        if (isNew) await cartRepository.AddAsync(cart, cancellationToken);
        await cartRepository.SaveChangesAsync(cancellationToken);

        // Mapped after saving so newly generated ids are included in the response.
        return cartMapper.ToResponseDto(cart);
    }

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
    public async Task<CartResponseDto> RemoveProductAsync(
        Guid cartId,
        Guid productId,
        string firebaseUid,
        CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetByOwnerAsync(cartId, firebaseUid, cancellationToken);
        if (cart is null) throw new NotFoundException("Cart not found.");
        if (cart.Order is not null) throw new InvalidStateException("A confirmed cart cannot be modified.");

        var removed = cart.RemoveProduct(productId);
        if (removed is null) throw new NotFoundException("Product not found in cart.");

        cartRepository.RemoveItem(removed);
        await cartRepository.SaveChangesAsync(cancellationToken);
        return cartMapper.ToResponseDto(cart);
    }
}
