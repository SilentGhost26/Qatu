using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.presentation.controllers;

public class OrderControllerTests
{
    private const string FirebaseUid = "customer-uid";
    private readonly Mock<IOrderService> _service = new();
    private readonly Guid _cartId = Guid.NewGuid();

    [Fact]
    public async Task GenerateOrder_WithValidIdentity_CreatesOrder()
    {
        var controller = CreateController();
        var order = new OrderResponseDto
        {
            Id = Guid.NewGuid(),
            CreatedOn = DateTimeOffset.UtcNow,
            Status = OrderStatus.Pending,
            Total = 42.50m,
            Items = new List<OrderItemResponseDto>
            {
                new() { ProductId = Guid.NewGuid(), Quantity = 2, UnitPrice = 10m, Subtotal = 20m },
                new() { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = 22.50m, Subtotal = 22.50m }
            }
        };

        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(order);

        var result = await controller.GenerateOrder(_cartId);

        Assert.Equal(StatusCodes.Status201Created, ((CreatedResult)result.Result!).StatusCode);
        Assert.Same(order, ((CreatedResult)result.Result!).Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GenerateOrder_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        var controller = CreateController(uid);

        var result = await controller.GenerateOrder(_cartId);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GenerateOrder_WhenCartIsEmpty_ReturnsConflict()
    {
        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStateException("The cart is empty."));

        var result = await CreateController().GenerateOrder(_cartId);

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public void Controller_RequiresCustomerAuthorization()
    {
        var authorization = Assert.Single(typeof(OrderController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true)
            .Cast<AuthorizeAttribute>());

        Assert.Equal(nameof(UserRole.Customer), authorization.Roles);
        Assert.Empty(typeof(OrderController).GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
    }

    [Fact]
    public async Task GenerateOrder_WithInvalidQuantity_ReturnsBadRequest()
    {
        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ArgumentOutOfRangeException("quantity", "Invalid quantity."));

        var result = await CreateController().GenerateOrder(_cartId);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task GenerateOrder_WithMissingCart_ReturnsNotFound()
    {
        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("private-database-host"));

        var result = await CreateController().GenerateOrder(_cartId);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task GenerateOrder_WithUnexpectedFailure_ReturnsGenericServerError()
    {
        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().GenerateOrder(_cartId);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", System.Text.Json.JsonSerializer.Serialize(error.Value));
    }

    [Fact]
    public async Task GenerateOrder_WhenRequestIsCancelled_PropagatesCancellationInsteadOfReturningServerError()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(service => service.GenerateOrderAsync(_cartId, FirebaseUid, cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CreateController().GenerateOrder(_cartId, cancellation.Token));
    }

    private OrderController CreateController(string? uid = FirebaseUid)
    {
        var claims = new List<Claim> { new("role", nameof(UserRole.Customer)) };
        if (uid is not null)
        {
            claims.Add(new Claim("user_id", uid));
        }

        return new OrderController(_service.Object, Mock.Of<ILogger<OrderController>>())
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth", "user_id", "role"))
                }
            }
        };
    }
}
