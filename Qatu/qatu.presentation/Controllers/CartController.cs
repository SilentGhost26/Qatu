using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Domain.Enums;

namespace Qatu.Controllers;

/// <summary>
/// Exposes quantity updates for the authenticated customer's cart.
/// </summary>
/// <param name="cartService">The service that updates quantities and recalculates cart amounts.</param>
/// <param name="logger">The logger used to record unexpected failures on the server.</param>
[ApiController]
[Route("/api/v1/carts")]
[Authorize(Roles = nameof(UserRole.Customer))]
public class CartController(ICartService cartService, ILogger<CartController> logger) : ControllerBase
{
    /// <summary>
    /// Returns a page of items in the authenticated customer's active cart.
    /// </summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The maximum number of items in the page.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The active cart with its current item availability, or an empty result.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ActiveCartResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ActiveCartResponseDto>> GetActiveCart(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            return Ok(await cartService.GetActiveCartAsync(firebaseUid, pageNumber, pageSize, cancellationToken));
        }
        catch (InvalidStructureException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Failed to retrieve the active cart.");
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "An unexpected error occurred while retrieving the cart." });
        }
    }

    /// <summary>
    /// Replaces the quantity of a product already in the authenticated customer's cart.
    /// </summary>
    /// <param name="cartId">The identifier of the customer's cart.</param>
    /// <param name="productId">The identifier of a product already in the cart.</param>
    /// <param name="request">The replacement quantity.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>
    /// The updated cart, or an error indicating invalid quantity, missing identity,
    /// an unavailable cart or product, a confirmed cart, or an unexpected server failure.
    /// </returns>
    [HttpPatch("{cartId:guid}/items/{productId:guid}/quantity")]
    [ProducesResponseType(typeof(CartResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CartResponseDto>> UpdateQuantity(
        Guid cartId,
        Guid productId,
        [FromBody] UpdateCartItemQuantityDto request,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            var cart = await cartService.UpdateQuantityAsync(
                cartId, productId, request.Quantity, firebaseUid, cancellationToken);
            return Ok(cart);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidStateException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Failed to update quantity for product {ProductId} in cart {CartId}.",
                productId, cartId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "An unexpected error occurred while updating the cart." });
        }
    }

    /// <summary>
    /// Adds a product to the authenticated customer's active cart, creating the cart if needed.
    /// </summary>
    /// <param name="request">The product identifier and the quantity to add.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>
    /// The updated cart, or an error indicating invalid quantity or stock, missing identity,
    /// an unavailable product, or an unexpected server failure.
    /// </returns>
    [HttpPost("items")]
    [ProducesResponseType(typeof(CartResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CartResponseDto>> AddProduct(
        [FromBody] AddCartItemDto request,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            var cart = await cartService.AddProductAsync(
                request.ProductId, request.Quantity, firebaseUid, cancellationToken);
            return Ok(cart);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidStateException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Failed to add product {ProductId} to the cart.", request.ProductId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "An unexpected error occurred while updating the cart." });
        }
    }

    /// <summary>
    /// Removes a product from the authenticated customer's cart.
    /// </summary>
    /// <param name="cartId">The identifier of the customer's cart.</param>
    /// <param name="productId">The identifier of the product to remove.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>
    /// The updated cart, or an error indicating missing identity, an unavailable cart or product,
    /// a confirmed cart, or an unexpected server failure.
    /// </returns>
    [HttpDelete("{cartId:guid}/items/{productId:guid}")]
    [ProducesResponseType(typeof(CartResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CartResponseDto>> RemoveProduct(
        Guid cartId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            var cart = await cartService.RemoveProductAsync(cartId, productId, firebaseUid, cancellationToken);
            return Ok(cart);
        }
        catch (NotFoundException exception)
        {
            return NotFound(new { message = exception.Message });
        }
        catch (InvalidStateException exception)
        {
            return Conflict(new { message = exception.Message });
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Failed to remove product {ProductId} from cart {CartId}.",
                productId, cartId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "An unexpected error occurred while updating the cart." });
        }
    }
}
