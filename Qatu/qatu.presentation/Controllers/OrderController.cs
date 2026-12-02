using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Domain.Enums;

namespace Qatu.Controllers;

/// <summary>
/// Exposes order generation for the authenticated customer.
/// </summary>
[ApiController]
[Route("/api/v1/orders")]
[Authorize(Roles = nameof(UserRole.Customer))]
public class OrderController(IOrderService orderService, ILogger<OrderController> logger) : ControllerBase
{
    [HttpPost("{cartId:guid}/generate")]
    [ProducesResponseType(typeof(OrderResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<OrderResponseDto>> GenerateOrder(
        [FromRoute] Guid cartId,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid))
        {
            return Unauthorized();
        }

        try
        {
            var order = await orderService.GenerateOrderAsync(cartId, firebaseUid, cancellationToken);
            return Created($"/api/v1/orders/{order.Id}", order);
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
            logger.LogError(exception, "Failed to generate an order for cart {CartId}.", cartId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "An unexpected error occurred while generating the order." });
        }
    }
}
