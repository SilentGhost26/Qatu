using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.presentation.controllers;

public class RequestControllerTests
{
    private const string Uid = "firebase-uid-1";

    private readonly Mock<IRequestService> _requestService = new();

    [Fact]
    public async Task SaveRequest_WithValidRequest_ReturnsCreatedResponse()
    {
        var request = CreateValidRequest();
        var response = CreateResponse(request);
        var controller = CreateController();

        _requestService
            .Setup(service => service.SaveRequestAsync(
                request, Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await controller.SaveRequest(request);

        var createdResult = Assert.IsType<CreatedResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status201Created, createdResult.StatusCode);
        Assert.Equal("/api/v1/salesperson-requests", createdResult.Location);
        Assert.Same(response, createdResult.Value);
    }

    [Fact]
    public async Task SaveRequest_WhenServiceRejectsStructure_ReturnsBadRequest()
    {
        var request = CreateValidRequest();
        var controller = CreateController();

        _requestService
            .Setup(service => service.SaveRequestAsync(
                request, Uid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStructureException("Invalid request"));

        var actionResult = await controller.SaveRequest(request);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task SaveRequest_WhenBusinessRuleIsViolated_ReturnsConflict()
    {
        var request = CreateValidRequest();
        var controller = CreateController();

        _requestService
            .Setup(service => service.SaveRequestAsync(
                request, Uid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStateException("A recent request already exists"));

        var actionResult = await controller.SaveRequest(request);

        var conflictResult = Assert.IsType<ConflictObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status409Conflict, conflictResult.StatusCode);
    }

    [Fact]
    public async Task SaveRequest_WhenServiceFailsUnexpectedly_ReturnsInternalServerError()
    {
        var request = CreateValidRequest();
        var controller = CreateController();

        _requestService
            .Setup(service => service.SaveRequestAsync(
                request, Uid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.SaveRequest(request);

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
    }

    [Fact]
    public async Task GetMyRequests_WithValidClaim_ReturnsUserRequests()
    {
        var requests = new[]
        {
            CreateResponse(CreateValidRequest(), RequestStatus.Pending),
            CreateResponse(CreateValidRequest(), RequestStatus.Rejected)
        };
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByFirebaseUidAsync(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(requests);

        var actionResult = await controller.GetMyRequests();

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(requests, okResult.Value);
    }

    [Fact]
    public async Task GetMyRequests_WithoutUserIdClaim_ReturnsUnauthorized()
    {
        var controller = CreateController(includeUserIdClaim: false);

        var actionResult = await controller.GetMyRequests();

        var unauthorizedResult = Assert.IsType<UnauthorizedResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthorizedResult.StatusCode);
        _requestService.Verify(
            service => service.GetByFirebaseUidAsync(
                It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetMyRequests_WhenServiceFails_ReturnsInternalServerError()
    {
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByFirebaseUidAsync(
                Uid, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.GetMyRequests();

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
    }

    [Fact]
    public async Task GetRequestById_WithExistingRequest_ReturnsOkResponse()
    {
        var requestId = Guid.NewGuid();
        var response = CreateResponse(CreateValidRequest(), RequestStatus.Accepted);
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByRequestId(
                requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await controller.GetRequestById(requestId);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(response, okResult.Value);
    }

    [Fact]
    public async Task GetRequestById_WhenServiceFails_ReturnsInternalServerError()
    {
        var requestId = Guid.NewGuid();
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByRequestId(
                requestId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.GetRequestById(requestId);

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
    }

    [Fact]
    public async Task UpdateState_WithExistingRequest_ReturnsOkResponse()
    {
        var requestId = Guid.NewGuid();
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Accepted
        };
        var response = CreateResponse(CreateValidRequest(), RequestStatus.Accepted);
        var controller = CreateController();

        _requestService
            .Setup(service => service.UpdateState(
                requestId, statusDto, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await controller.UpdateState(requestId, statusDto);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(response, okResult.Value);
    }

    [Fact]
    public async Task UpdateState_WhenRequestDoesNotExist_ReturnsNotFound()
    {
        var requestId = Guid.NewGuid();
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Rejected
        };
        var controller = CreateController();

        _requestService
            .Setup(service => service.UpdateState(
                requestId, statusDto, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("request not found"));

        var actionResult = await controller.UpdateState(requestId, statusDto);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task UpdateState_WhenServiceFailsUnexpectedly_ReturnsInternalServerError()
    {
        var requestId = Guid.NewGuid();
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Accepted
        };
        var controller = CreateController();

        _requestService
            .Setup(service => service.UpdateState(
                requestId, statusDto, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.UpdateState(requestId, statusDto);

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
    }

    [Fact]
    public async Task GetAllRequests_WithValidPagination_ReturnsPagedResponse()
    {
        var response = new PagedResponse<RequestResponseDto>
        {
            Items = [CreateResponse(CreateValidRequest())],
            PageNumber = 2,
            PageSize = 10,
            TotalItems = 21,
            TotalPages = 3
        };
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByPaginationAsync(
                2, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);

        var actionResult = await controller.GetAllRequests(2, 10);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(response, okResult.Value);
    }

    [Fact]
    public async Task GetAllRequests_WithInvalidPagination_ReturnsBadRequest()
    {
        var controller = CreateController();

        _requestService
            .Setup(service => service.GetByPaginationAsync(
                0, 10, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStructureException(
                "PageNumber must be greater than or equal to 1"));

        var actionResult = await controller.GetAllRequests(0, 10);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task GetRequestById_WithInvalidIdentifier_ReturnsBadRequest()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _requestService.Setup(service => service.GetByRequestId(id, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidStructureException("Request failed."));

        var result = await CreateController().GetRequestById(id);

        Assert.Equal(400, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetRequestById_WithMissingRequest_ReturnsNotFound()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _requestService.Setup(service => service.GetByRequestId(id, It.IsAny<CancellationToken>())).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateController().GetRequestById(id);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetRequestById_WithConflictingState_ReturnsConflict()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _requestService.Setup(service => service.GetByRequestId(id, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidStateException("Request failed."));

        var result = await CreateController().GetRequestById(id);

        Assert.Equal(409, Assert.IsType<ConflictObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task UpdateState_WithInvalidStatus_ReturnsBadRequest()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var status = new UpdateStatusRequestDto { Status = RequestStatus.Accepted };
        _requestService.Setup(service => service.UpdateState(id, status, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidStructureException("Request failed."));

        var result = await CreateController().UpdateState(id, status);

        Assert.Equal(400, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task UpdateState_WithAlreadyEvaluatedRequest_ReturnsConflict()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var status = new UpdateStatusRequestDto { Status = RequestStatus.Accepted };
        _requestService.Setup(service => service.UpdateState(id, status, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidStateException("Request failed."));

        var result = await CreateController().UpdateState(id, status);

        Assert.Equal(409, Assert.IsType<ConflictObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetAllRequests_WithMissingRequests_ReturnsNotFound()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _requestService.Setup(service => service.GetByPaginationAsync(2, 10, It.IsAny<CancellationToken>())).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateController().GetAllRequests(2, 10);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetAllRequests_WithUnexpectedFailure_ReturnsServerError()
    {
        var id = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _requestService.Setup(service => service.GetByPaginationAsync(2, 10, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateController().GetAllRequests(2, 10);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetAllRequests_WithoutPagination_ReturnsTheCompleteResult()
    {
        using var cancellation = new CancellationTokenSource();
        ICollection<RequestResponseDto> response = [CreateResponse(CreateValidRequest())];
        _requestService.Setup(service => service.GetAllAsync(cancellation.Token)).ReturnsAsync(response);

        var result = await CreateController().GetAllRequests(cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _requestService.Verify(service => service.GetAllAsync(cancellation.Token), Times.Once);
    }
    [Fact]
    public async Task GetAllRequests_WithoutPaginationAndNoRequests_ReturnsNotFound()
    {
        _requestService.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateController().GetAllRequests(CancellationToken.None);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetAllRequests_WithoutPaginationAndUnexpectedFailure_ReturnsServerError()
    {
        _requestService.Setup(service => service.GetAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateController().GetAllRequests(CancellationToken.None);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }


    private RequestController CreateController(bool includeUserIdClaim = true)
    {
        var claims = includeUserIdClaim
            ? new[] { new Claim("user_id", Uid) }
            : [];
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        return new RequestController(_requestService.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = principal }
            }
        };
    }

    private static CreateRequestDto CreateValidRequest()
    {
        return new CreateRequestDto
        {
            SellerType = SellerType.Company,
            Address = "123 Test Street",
            CompanyName = "Qatu Company",
            BusinessField = "Technology"
        };
    }

    private static RequestResponseDto CreateResponse(
        CreateRequestDto request,
        RequestStatus status = RequestStatus.Pending)
    {
        return new RequestResponseDto
        {
            UserId = Guid.NewGuid().ToString(),
            SellerType = request.SellerType!.Value,
            Address = request.Address,
            CompanyName = request.CompanyName,
            BusinessField = request.BusinessField,
            Status = status,
            CreatedOn = DateTimeOffset.UtcNow
        };
    }
}
