using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service;
using qatu.application.service.impl;
using qatu.application.service.impl.email;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class RequestServiceImplTests
{
    private const string Uid = "firebase-uid-1";

    private readonly Mock<IEmailService> _emailService = new();
    private readonly Mock<IRequestRepository> _requestRepository = new();
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<ISalespersonRepository> _salespersonRepository = new();
    private readonly Mock<IRoleService> _roleService = new();
    private readonly RequestServiceImpl _service;

    public RequestServiceImplTests()
    {
        _service = new RequestServiceImpl(
            _emailService.Object,
            _requestRepository.Object,
            _userRepository.Object,
            _salespersonRepository.Object,
            _roleService.Object,
            new RequestMapper(),
            new SalespersonMapper());
    }

    [Fact]
    public async Task SaveRequestAsync_WithValidIndividualRequest_SavesPendingRequestWithoutCompanyData()
    {
        var user = CreateUser();
        var requestDto = CreateValidRequest(SellerType.Individual);
        requestDto.CompanyName = "Data that should not be stored";
        requestDto.BusinessField = "Data that should not be stored";
        QatuRequest? savedRequest = null;

        SetupUserAndCurrentRequests(user, []);
        _requestRepository
            .Setup(repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()))
            .Callback<QatuRequest, CancellationToken>((request, _) => savedRequest = request)
            .ReturnsAsync((QatuRequest request, CancellationToken _) => request);

        var result = await _service.SaveRequestAsync(requestDto, Uid);

        Assert.NotNull(savedRequest);
        Assert.Equal(user.Id, savedRequest.UserId);
        Assert.Equal(SellerType.Individual, savedRequest.SellerType);
        Assert.Equal(RequestStatus.Pending, savedRequest.Status);
        Assert.Null(savedRequest.CompanyName);
        Assert.Null(savedRequest.BusinessField);
        Assert.Equal(RequestStatus.Pending, result.Status);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SaveRequestAsync_WithValidCompanyRequest_PreservesCompanyData()
    {
        var user = CreateUser();
        var requestDto = CreateValidRequest(SellerType.Company);

        SetupUserAndCurrentRequests(user, []);
        _requestRepository
            .Setup(repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuRequest request, CancellationToken _) => request);

        var result = await _service.SaveRequestAsync(requestDto, Uid);

        Assert.Equal(SellerType.Company, result.SellerType);
        Assert.Equal(requestDto.CompanyName, result.CompanyName);
        Assert.Equal(requestDto.BusinessField, result.BusinessField);
        Assert.Equal(RequestStatus.Pending, result.Status);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.Is<QatuRequest>(request =>
                    request.CompanyName == requestDto.CompanyName &&
                    request.BusinessField == requestDto.BusinessField),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task SaveRequestAsync_WhenUserDoesNotExist_ThrowsNotFoundException()
    {
        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuUser?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.SaveRequestAsync(CreateValidRequest(), Uid));

        Assert.Equal("User not found", exception.Message);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SaveRequestAsync_WhenUserIsAlreadySalesperson_ThrowsInvalidStateException()
    {
        var user = CreateUser(UserRole.Salesperson);

        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<InvalidStateException>(
            () => _service.SaveRequestAsync(CreateValidRequest(), Uid));

        Assert.Equal("You already are a salesperson", exception.Message);
        _requestRepository.Verify(
            repository => repository.GetByUserIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SaveRequestAsync_WithMissingSellerType_ThrowsInvalidStructureException()
    {
        var user = CreateUser();
        var requestDto = CreateValidRequest();
        requestDto.SellerType = null;

        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.SaveRequestAsync(requestDto, Uid));

        Assert.Equal(
            "Invalid SellerType value. Valid values: Individual - Company",
            exception.Message);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(null, "Technology", "CompanyName is mandatory for companies")]
    [InlineData("   ", "Technology", "CompanyName is mandatory for companies")]
    [InlineData("Qatu Company", null, "BusinessField is mandatory for companies")]
    [InlineData("Qatu Company", "   ", "BusinessField is mandatory for companies")]
    public async Task SaveRequestAsync_WithInvalidCompanyData_ThrowsInvalidStructureException(
        string? companyName,
        string? businessField,
        string expectedMessage)
    {
        var user = CreateUser();
        var requestDto = CreateValidRequest(SellerType.Company);
        requestDto.CompanyName = companyName;
        requestDto.BusinessField = businessField;

        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.SaveRequestAsync(requestDto, Uid));

        Assert.Equal(expectedMessage, exception.Message);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SaveRequestAsync_WhenPreviousRequestIsLessThanThirtyDaysOld_ThrowsInvalidStateException()
    {
        var user = CreateUser();
        var recentRequest = CreateRequestEntity(user.Id, DateTimeOffset.Now.AddDays(-29));

        SetupUserAndCurrentRequests(user, [recentRequest]);

        var exception = await Assert.ThrowsAsync<InvalidStateException>(
            () => _service.SaveRequestAsync(CreateValidRequest(), Uid));

        Assert.Equal("The minimum time to send another request is 30 days", exception.Message);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task SaveRequestAsync_WhenPreviousRequestIsMoreThanThirtyDaysOld_SavesRequest()
    {
        var user = CreateUser();
        var oldRequest = CreateRequestEntity(user.Id, DateTimeOffset.Now.AddDays(-31));

        SetupUserAndCurrentRequests(user, [oldRequest]);
        _requestRepository
            .Setup(repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuRequest request, CancellationToken _) => request);

        var result = await _service.SaveRequestAsync(CreateValidRequest(), Uid);

        Assert.Equal(RequestStatus.Pending, result.Status);
        _requestRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task GetByFirebaseUidAsync_WithExistingRequests_ReturnsMappedRequests()
    {
        var userId = Guid.NewGuid();
        var requests = new[]
        {
            CreateRequestEntity(userId, DateTimeOffset.UtcNow.AddDays(-2), RequestStatus.Pending),
            CreateRequestEntity(userId, DateTimeOffset.UtcNow.AddDays(-40), RequestStatus.Rejected)
        };

        _requestRepository
            .Setup(repository => repository.GetByFirebaseUidAsync(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(requests);

        var result = (await _service.GetByFirebaseUidAsync(Uid)).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(RequestStatus.Pending, result[0].Status);
        Assert.Equal(RequestStatus.Rejected, result[1].Status);
        Assert.All(result, request => Assert.Equal(userId.ToString(), request.UserId));
    }

    [Fact]
    public async Task GetByRequestId_WithExistingRequest_ReturnsMappedRequest()
    {
        var request = CreateRequestEntity(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            RequestStatus.Accepted);

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var result = await _service.GetByRequestId(request.Id);

        Assert.Equal(RequestStatus.Accepted, result.Status);
        Assert.Equal(request.Address, result.Address);
    }

    [Fact]
    public async Task GetByRequestId_WhenRequestDoesNotExist_ThrowsNotFoundException()
    {
        var requestId = Guid.NewGuid();

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuRequest?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetByRequestId(requestId));

        Assert.Equal("Request not found", exception.Message);
    }

    [Fact]
    public async Task UpdateState_WithPendingRequest_UpdatesAndReturnsAcceptedRequest()
    {
        var user = CreateUser();
        var request = CreateRequestEntity(
            user.Id,
            DateTimeOffset.UtcNow,
            RequestStatus.Pending);
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Accepted
        };

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _requestRepository
            .Setup(repository => repository.UpdateStateAsync(
                request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _salespersonRepository
            .Setup(repository => repository.SaveAsync(
                It.IsAny<QatuSalesperson>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuSalesperson salesperson, CancellationToken _) => salesperson);
        _userRepository
            .Setup(repository => repository.UpdateRoleAsync(
                user.Id, UserRole.Salesperson, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _emailService
            .Setup(service => service.SendNotificationEmailAsync(
                user.Email,
                EmailTemplates.GetAcceptedRequestSubject(),
                EmailTemplates.GetAcceptedRequestBody(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _service.UpdateState(request.Id, statusDto);

        Assert.Equal(RequestStatus.Accepted, request.Status);
        Assert.Equal(RequestStatus.Accepted, result.Status);
        _requestRepository.Verify(
            repository => repository.UpdateStateAsync(
                request, It.IsAny<CancellationToken>()),
            Times.Once);
        _salespersonRepository.Verify(
            repository => repository.SaveAsync(
                It.Is<QatuSalesperson>(salesperson =>
                    salesperson.UserId == request.UserId &&
                    salesperson.SellerType == request.SellerType &&
                    salesperson.Address == request.Address),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _userRepository.Verify(
            repository => repository.UpdateRoleAsync(
                user.Id, UserRole.Salesperson, It.IsAny<CancellationToken>()),
            Times.Once);
        _roleService.Verify(
            service => service.AssignNewRolesAsync(
                user.FirebaseUid, new [] {UserRole.Salesperson}, It.IsAny<CancellationToken>()),
            Times.Once);
        _emailService.Verify(
            service => service.SendNotificationEmailAsync(
                user.Email,
                EmailTemplates.GetAcceptedRequestSubject(),
                EmailTemplates.GetAcceptedRequestBody(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateState_WithRejectedStatus_DoesNotCreateSalespersonOrAssignRole()
    {
        var user = CreateUser();
        var request = CreateRequestEntity(
            user.Id,
            DateTimeOffset.UtcNow,
            RequestStatus.Pending);
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Rejected
        };

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _requestRepository
            .Setup(repository => repository.UpdateStateAsync(
                request, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _userRepository
            .Setup(repository => repository.GetByIdAsync(
                user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _emailService
            .Setup(service => service.SendNotificationEmailAsync(
                user.Email,
                EmailTemplates.GetRejectedRequestSubject(),
                EmailTemplates.GetRejectedRequestBody(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _service.UpdateState(request.Id, statusDto);

        Assert.Equal(RequestStatus.Rejected, result.Status);
        _salespersonRepository.Verify(
            repository => repository.SaveAsync(
                It.IsAny<QatuSalesperson>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _userRepository.Verify(
            repository => repository.UpdateRoleAsync(
                It.IsAny<Guid>(), It.IsAny<UserRole>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _roleService.Verify(
            service => service.AddNewRoleAsync(
                It.IsAny<string>(), It.IsAny<UserRole>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _emailService.Verify(
            service => service.SendNotificationEmailAsync(
                user.Email,
                EmailTemplates.GetRejectedRequestSubject(),
                EmailTemplates.GetRejectedRequestBody(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task UpdateState_WithUndefinedStatus_ThrowsInvalidStructureException()
    {
        var statusDto = new UpdateStatusRequestDto
        {
            Status = (RequestStatus)99
        };

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.UpdateState(Guid.NewGuid(), statusDto));

        Assert.Equal("Invalid status. Valid values: Accepted, Rejected", exception.Message);
        _requestRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _requestRepository.Verify(
            repository => repository.UpdateStateAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateState_WithPendingAsNewStatus_ThrowsInvalidStateException()
    {
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Pending
        };

        var exception = await Assert.ThrowsAsync<InvalidStateException>(
            () => _service.UpdateState(Guid.NewGuid(), statusDto));

        Assert.Equal("Invalid status. You cannot update a status to pending", exception.Message);
        _requestRepository.Verify(
            repository => repository.GetByIdAsync(
                It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task UpdateState_WhenRequestDoesNotExist_ThrowsNotFoundException()
    {
        var requestId = Guid.NewGuid();
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Rejected
        };

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuRequest?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.UpdateState(requestId, statusDto));

        Assert.Equal("request not found", exception.Message);
        _requestRepository.Verify(
            repository => repository.UpdateStateAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData(RequestStatus.Accepted)]
    [InlineData(RequestStatus.Rejected)]
    public async Task UpdateState_WhenRequestWasAlreadyEvaluated_ThrowsInvalidStateException(
        RequestStatus currentStatus)
    {
        var request = CreateRequestEntity(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            currentStatus);
        var statusDto = new UpdateStatusRequestDto
        {
            Status = RequestStatus.Accepted
        };

        _requestRepository
            .Setup(repository => repository.GetByIdAsync(
                request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var exception = await Assert.ThrowsAsync<InvalidStateException>(
            () => _service.UpdateState(request.Id, statusDto));

        Assert.Equal("Request already evaluated", exception.Message);
        _requestRepository.Verify(
            repository => repository.UpdateStateAsync(
                It.IsAny<QatuRequest>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task GetByPaginationAsync_WithValidPage_ReturnsItemsAndMetadata()
    {
        var userId = Guid.NewGuid();
        var requests = new List<QatuRequest>
        {
            CreateRequestEntity(userId, DateTimeOffset.UtcNow, RequestStatus.Pending),
            CreateRequestEntity(userId, DateTimeOffset.UtcNow.AddDays(-1), RequestStatus.Rejected)
        };

        _requestRepository
            .Setup(repository => repository.GetByPagination(
                2, 2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(requests);
        _requestRepository
            .Setup(repository => repository.CountAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(5);

        var result = await _service.GetByPaginationAsync(2, 2);

        Assert.Equal(2, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalItems);
        Assert.Equal(3, result.TotalPages);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(RequestStatus.Pending, result.Items.First().Status);
    }

    [Theory]
    [InlineData(0, 10, "PageNumber must be greater than or equal to 1")]
    [InlineData(1, 0, "PageSize must be between 1 and 100")]
    [InlineData(1, 101, "PageSize must be between 1 and 100")]
    public async Task GetByPaginationAsync_WithInvalidParameters_ThrowsInvalidStructureException(
        int pageNumber,
        int pageSize,
        string expectedMessage)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.GetByPaginationAsync(pageNumber, pageSize));

        Assert.Equal(expectedMessage, exception.Message);
        _requestRepository.Verify(
            repository => repository.GetByPagination(
                It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _requestRepository.Verify(
            repository => repository.CountAsync(It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private void SetupUserAndCurrentRequests(
        QatuUser user,
        IEnumerable<QatuRequest> currentRequests)
    {
        _userRepository
            .Setup(repository => repository.GetByFirebaseUid(
                Uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _requestRepository
            .Setup(repository => repository.GetByUserIdAsync(
                user.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(currentRequests);
    }

    private static CreateRequestDto CreateValidRequest(
        SellerType sellerType = SellerType.Individual)
    {
        return new CreateRequestDto
        {
            SellerType = sellerType,
            Address = "123 Test Street",
            CompanyName = sellerType == SellerType.Company ? "Qatu Company" : null,
            BusinessField = sellerType == SellerType.Company ? "Technology" : null
        };
    }

    private static QatuUser CreateUser(UserRole role = UserRole.Customer)
    {
        return new QatuUser
        {
            Id = Guid.NewGuid(),
            FirebaseUid = Uid,
            Username = "test-user",
            Name = "Test User",
            Email = "test@mail.com",
            Role = role
        };
    }

    private static QatuRequest CreateRequestEntity(
        Guid userId,
        DateTimeOffset createdOn,
        RequestStatus status = RequestStatus.Pending)
    {
        return new QatuRequest
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            SellerType = SellerType.Individual,
            Address = "123 Test Street",
            Status = status,
            CreatedOn = createdOn
        };
    }
}
