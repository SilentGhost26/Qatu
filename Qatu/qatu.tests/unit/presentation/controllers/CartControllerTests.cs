using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.presentation.controllers;

public class CartControllerTests
{
    private const string FirebaseUid = "customer-uid";
    private readonly Mock<ICartService> _service = new();
    private readonly Guid _cartId = Guid.NewGuid();
    private readonly Guid _productId = Guid.NewGuid();

    [Fact]
    public async Task UpdateQuantity_WithValidIdentity_PassesTokenIdentityAndReturnsUpdatedCart()
    {
        var controller = CreateController();
        var request = new UpdateCartItemQuantityDto { Quantity = 3 };
        var response = new CartResponseDto { Id = _cartId, Total = 30m };
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.UpdateQuantityAsync(
                _cartId, _productId, request.Quantity, FirebaseUid, cancellation.Token))
            .ReturnsAsync(response);

        var result = await controller.UpdateQuantity(_cartId, _productId, request, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.UpdateQuantityAsync(
            _cartId, _productId, 3, FirebaseUid, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task UpdateQuantity_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        var controller = CreateController(uid);

        var result = await controller.UpdateQuantity(
            _cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 1 });

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuantity_WhenQuantityExceedsStock_ReturnsBadRequest()
    {
        SetupFailure(new ArgumentOutOfRangeException("quantity", "Quantity cannot exceed available stock."));

        var result = await CreateController().UpdateQuantity(
            _cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 11 });

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateQuantity_WhenOwnedCartOrProductIsMissing_ReturnsNotFound()
    {
        SetupFailure(new NotFoundException("Cart not found."));

        var result = await CreateController().UpdateQuantity(
            _cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 1 });

        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateQuantity_WhenCartIsConfirmed_ReturnsConflict()
    {
        SetupFailure(new InvalidStateException("A confirmed cart cannot be modified."));

        var result = await CreateController().UpdateQuantity(
            _cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 1 });

        Assert.IsType<ConflictObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateQuantity_WhenServiceFailsUnexpectedly_ReturnsGenericServerError()
    {
        const string internalDetails = "Internal connection failure: test-database-host";
        SetupFailure(new InvalidOperationException(internalDetails));

        var result = await CreateController().UpdateQuantity(
            _cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 1 });

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, error.StatusCode);
        var body = JsonSerializer.Serialize(error.Value);
        Assert.Contains("An unexpected error occurred while updating the cart.", body);
        Assert.DoesNotContain(internalDetails, body);
    }

    [Fact]
    public void Controller_RequiresCustomerAuthorization()
    {
        var authorization = Assert.Single(typeof(CartController)
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());

        Assert.Equal(nameof(UserRole.Customer), authorization.Roles);
        Assert.Empty(typeof(CartController).GetCustomAttributes(typeof(AllowAnonymousAttribute), true));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void QuantityDto_WithNonPositiveQuantity_FailsValidation(int quantity)
    {
        var request = new UpdateCartItemQuantityDto { Quantity = quantity };
        var errors = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(request, new ValidationContext(request), errors, true);

        Assert.False(valid);
        Assert.Contains(errors, error => error.MemberNames.Contains(nameof(request.Quantity)));
    }

    [Fact]
    public async Task GetActiveCart_WithValidIdentity_UsesTokenIdentityAndReturnsTheCart()
    {
        using var cancellation = new CancellationTokenSource();

        var response = new ActiveCartResponseDto { Id = _cartId, Total = 25m, Items = new PagedResponse<CartItemResponseDto> { Items = [new() { ProductId = _productId, ProductName = "Tea", Quantity = 1, UnitPrice = 5m, Subtotal = 5m }], PageNumber = 2, PageSize = 3, TotalItems = 4, TotalPages = 2 } };
        _service.Setup(service => service.GetActiveCartAsync(FirebaseUid, 2, 3, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().GetActiveCart(2, 3, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetActiveCartAsync(FirebaseUid, 2, 3, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetActiveCart_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        using var cancellation = new CancellationTokenSource();


        var result = await CreateController(uid).GetActiveCart(2, 3, cancellation.Token);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetActiveCart_WithInvalidPagination_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();

        _service.Setup(service => service.GetActiveCartAsync(FirebaseUid, 2, 3, cancellation.Token)).ThrowsAsync(new InvalidStructureException("private-database-host"));

        var result = await CreateController().GetActiveCart(2, 3, cancellation.Token);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task GetActiveCart_WithUnexpectedServiceFailure_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();

        _service.Setup(service => service.GetActiveCartAsync(FirebaseUid, 2, 3, cancellation.Token)).ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().GetActiveCart(2, 3, cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }

    [Fact]
    public async Task AddProduct_WithValidIdentity_UsesTokenIdentityAndReturnsTheCart()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };
        var response = new CartResponseDto { Id = _cartId, Total = 25m,
            Items = [new() { ProductId = _productId, ProductName = "Tea", Quantity = 2, UnitPrice = 12.50m, Subtotal = 25m }] };
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().AddProduct(request, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task AddProduct_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };

        var result = await CreateController(uid).AddProduct(request, cancellation.Token);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AddProduct_WithQuantityOutsideStock_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token)).ThrowsAsync(new ArgumentOutOfRangeException("quantity", "Quantity exceeds available stock."));

        var result = await CreateController().AddProduct(request, cancellation.Token);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task AddProduct_WithMissingCartOrProduct_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token)).ThrowsAsync(new NotFoundException("private-database-host"));

        var result = await CreateController().AddProduct(request, cancellation.Token);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task AddProduct_WithConfirmedCart_ReturnsConflict()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token)).ThrowsAsync(new InvalidStateException("private-database-host"));

        var result = await CreateController().AddProduct(request, cancellation.Token);

        var error = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public async Task AddProduct_WithUnexpectedServiceFailure_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();
        var request = new AddCartItemDto { ProductId = _productId, Quantity = 2 };
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token)).ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().AddProduct(request, cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }

    [Fact]
    public async Task RemoveProduct_WithValidIdentity_UsesTokenIdentityAndReturnsTheCart()
    {
        using var cancellation = new CancellationTokenSource();

        var response = new CartResponseDto { Id = _cartId, Total = 0m };
        _service.Setup(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().RemoveProduct(_cartId, _productId, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RemoveProduct_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        using var cancellation = new CancellationTokenSource();


        var result = await CreateController(uid).RemoveProduct(_cartId, _productId, cancellation.Token);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task RemoveProduct_WithMissingCartOrProduct_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();

        _service.Setup(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token)).ThrowsAsync(new NotFoundException("private-database-host"));

        var result = await CreateController().RemoveProduct(_cartId, _productId, cancellation.Token);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task RemoveProduct_WithConfirmedCart_ReturnsConflict()
    {
        using var cancellation = new CancellationTokenSource();

        _service.Setup(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token)).ThrowsAsync(new InvalidStateException("private-database-host"));

        var result = await CreateController().RemoveProduct(_cartId, _productId, cancellation.Token);

        var error = Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(409, error.StatusCode);
    }

    [Fact]
    public async Task RemoveProduct_WithUnexpectedServiceFailure_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();

        _service.Setup(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token)).ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().RemoveProduct(_cartId, _productId, cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }


    private void SetupFailure(Exception exception)
    {
        _service.Setup(service => service.UpdateQuantityAsync(
                _cartId, _productId, It.IsAny<int>(), FirebaseUid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);
    }

    [Fact]
    public async Task GetActiveCart_WhenRequestIsCancelled_PropagatesCancellationInsteadOfReturningServerError()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(service => service.GetActiveCartAsync(FirebaseUid, 1, 10, cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CreateController().GetActiveCart(cancellationToken: cancellation.Token));
    }

    [Fact]
    public async Task UpdateQuantity_WhenRequestIsCancelled_PropagatesCancellationInsteadOfReturningServerError()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(service => service.UpdateQuantityAsync(_cartId, _productId, 2, FirebaseUid, cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CreateController().UpdateQuantity(_cartId, _productId, new UpdateCartItemQuantityDto { Quantity = 2 }, cancellation.Token));
    }

    [Fact]
    public async Task AddProduct_WhenRequestIsCancelled_PropagatesCancellationInsteadOfReturningServerError()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(service => service.AddProductAsync(_productId, 2, FirebaseUid, cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CreateController().AddProduct(new AddCartItemDto { ProductId = _productId, Quantity = 2 }, cancellation.Token));
    }

    [Fact]
    public async Task RemoveProduct_WhenRequestIsCancelled_PropagatesCancellationInsteadOfReturningServerError()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        _service.Setup(service => service.RemoveProductAsync(_cartId, _productId, FirebaseUid, cancellation.Token))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            CreateController().RemoveProduct(_cartId, _productId, cancellation.Token));
    }

    private CartController CreateController(string? uid = FirebaseUid)
    {
        var claims = new List<Claim> { new("role", nameof(UserRole.Customer)) };
        if (uid is not null) claims.Add(new Claim("user_id", uid));
        return new CartController(_service.Object, Mock.Of<ILogger<CartController>>())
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
