using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;

namespace qatu.tests.unit.presentation.controllers;

public class UserControllerTests
{
    private const string Uid = "firebase-uid-1";
    private const string Email = "test@mail.com";

    private readonly Mock<IUserService> _userService = new();

    [Fact]
    public async Task SaveUser_WithValidClaims_ReturnsCreatedResponse()
    {
        var request = CreateValidRequest();
        var response = CreateResponse(request);
        var controller = CreateController();

        _userService
            .Setup(service => service.RegisterAsync(
                request, Uid, Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await controller.SaveUser(request);

        var createdResult = Assert.IsType<CreatedResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.Equal("/api/v1/users/register", createdResult.Location);
        Assert.Same(response, createdResult.Value);
    }

    [Fact]
    public async Task SaveUser_WhenServiceRejectsInput_ReturnsBadRequest()
    {
        var request = CreateValidRequest();
        var controller = CreateController();

        _userService
            .Setup(service => service.RegisterAsync(
                request, Uid, Email, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStructureException("Username is mandatory"));

        var actionResult = await controller.SaveUser(request);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task SaveUser_WhenServiceFailsUnexpectedly_ReturnsInternalServerError()
    {
        var request = CreateValidRequest();
        var controller = CreateController();

        _userService
            .Setup(service => service.RegisterAsync(
                request, Uid, Email, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.SaveUser(request);

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
        var response = JsonSerializer.SerializeToElement(errorResult.Value);
        Assert.Equal("An unexpected error occurred while registering the user.",
            response.GetProperty("message").GetString());
        Assert.DoesNotContain("Unexpected failure", response.ToString());
    }

    private UserController CreateController()
    {
        var claims = new[]
        {
            new Claim("user_id", Uid),
            new Claim("email", Email)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        return new UserController(_userService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };
    }

    private static UserRegisterDto CreateValidRequest()
    {
        return new UserRegisterDto
        {
            Username = "test-user",
            Name = "Test User"
        };
    }

    private static UserResponseDto CreateResponse(UserRegisterDto request)
    {
        return new UserResponseDto
        {
            FirebaseUid = Uid,
            Email = Email,
            Username = request.Username,
            Name = request.Name
        };
    }
}
