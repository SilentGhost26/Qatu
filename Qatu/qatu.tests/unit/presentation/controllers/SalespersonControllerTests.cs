using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.presentation.controllers;

public class SalespersonControllerTests
{
    private const string Uid = "salesperson-uid";
    private static readonly Guid SalespersonId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly Mock<ISalespersonService> _service = new();

    [Fact]
    public async Task GetByPagination_WithValidRequest_ReturnsTheRequestedPage()
    {
        using var cancellation = new CancellationTokenSource();
        var response = new PagedResponse<SalespersonResponseDto> { Items = [CreateResponse()], PageNumber = 2, PageSize = 3, TotalItems = 4, TotalPages = 2 };
        _service.Setup(service => service.GetByPaginationAsync(2, 3, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().GetByPagination(2, 3, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetByPaginationAsync(2, 3, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetByPagination_WithInvalidInput_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetByPaginationAsync(2, 3, cancellation.Token))
            .ThrowsAsync(new InvalidStructureException("Invalid salesperson request."));

        var result = await CreateController().GetByPagination(2, 3, cancellation.Token);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task GetByPagination_WhenSalespersonIsMissing_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetByPaginationAsync(2, 3, cancellation.Token))
            .ThrowsAsync(new NotFoundException("Salesperson not found."));

        var result = await CreateController().GetByPagination(2, 3, cancellation.Token);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task GetByPagination_WhenServiceFailsUnexpectedly_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetByPaginationAsync(2, 3, cancellation.Token))
            .ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().GetByPagination(2, 3, cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }

    [Fact]
    public async Task GetById_WithValidRequest_ReturnsTheRequestedSalesperson()
    {
        using var cancellation = new CancellationTokenSource();
        var response = CreateResponse();
        _service.Setup(service => service.GetSalespersonByIdAsync(SalespersonId, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().GetById(SalespersonId, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetSalespersonByIdAsync(SalespersonId, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetById_WithInvalidInput_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByIdAsync(SalespersonId, cancellation.Token))
            .ThrowsAsync(new InvalidStructureException("Invalid salesperson request."));

        var result = await CreateController().GetById(SalespersonId, cancellation.Token);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenSalespersonIsMissing_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByIdAsync(SalespersonId, cancellation.Token))
            .ThrowsAsync(new NotFoundException("Salesperson not found."));

        var result = await CreateController().GetById(SalespersonId, cancellation.Token);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task GetById_WhenServiceFailsUnexpectedly_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByIdAsync(SalespersonId, cancellation.Token))
            .ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().GetById(SalespersonId, cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }

    [Fact]
    public async Task GetByFirebaseId_WithValidRequest_ReturnsTheAuthenticatedSalesperson()
    {
        using var cancellation = new CancellationTokenSource();
        var response = CreateResponse();
        _service.Setup(service => service.GetSalespersonByFirebaseIdAsync(Uid, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().GetByFirebaseId(cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetSalespersonByFirebaseIdAsync(Uid, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetByFirebaseId_WithInvalidInput_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByFirebaseIdAsync(Uid, cancellation.Token))
            .ThrowsAsync(new InvalidStructureException("Invalid salesperson request."));

        var result = await CreateController().GetByFirebaseId(cancellation.Token);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task GetByFirebaseId_WhenSalespersonIsMissing_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByFirebaseIdAsync(Uid, cancellation.Token))
            .ThrowsAsync(new NotFoundException("Salesperson not found."));

        var result = await CreateController().GetByFirebaseId(cancellation.Token);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task GetByFirebaseId_WhenServiceFailsUnexpectedly_ReturnsGenericServerError()
    {
        using var cancellation = new CancellationTokenSource();
        _service.Setup(service => service.GetSalespersonByFirebaseIdAsync(Uid, cancellation.Token))
            .ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateController().GetByFirebaseId(cancellation.Token);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", JsonSerializer.Serialize(error.Value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetByFirebaseId_WithoutTokenIdentity_ReturnsUnauthorizedWithoutQueryingService(string? uid)
    {
        var result = await CreateController(uid).GetByFirebaseId();

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public void GetByFirebaseId_DeclaresSalespersonAuthorization()
    {
        var attribute = Assert.Single(typeof(SalespersonController).GetMethod(nameof(SalespersonController.GetByFirebaseId))!
            .GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());

        Assert.Equal(nameof(UserRole.Salesperson), attribute.Roles);
    }

    private SalespersonController CreateController(string? uid = Uid)
    {
        var claims = new List<Claim> { new("sub", "another-identity") };
        if (uid is not null) claims.Add(new Claim("user_id", uid));
        return new SalespersonController(_service.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "UnitTest")) }
            }
        };
    }

    private static SalespersonResponseDto CreateResponse()
    {
        return new SalespersonResponseDto { Id = SalespersonId.ToString(), UserId = Uid,
            Username = "seller", Address = "123 Main Street", SellerType = SellerType.Individual };
    }
}
