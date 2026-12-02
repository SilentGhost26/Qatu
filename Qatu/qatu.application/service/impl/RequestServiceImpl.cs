using System.Security.Authentication;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service.impl.email;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.application.service.impl;

public class RequestServiceImpl(
    IEmailService emailService,
    IRequestRepository requestRepository, 
    IUserRepository userRepository, 
    ISalespersonRepository salespersonRepository,
    IRoleService roleService,
    RequestMapper requestMapper,
    SalespersonMapper salespersonMapper) : IRequestService
{
    private const int MaxPageSize = 100;

    public async Task<RequestResponseDto> SaveRequestAsync(CreateRequestDto requestDto, string firebaseUid, CancellationToken cancellationToken = default)
    {
        var requestingUser = await userRepository.GetByFirebaseUid(firebaseUid, cancellationToken);
        if (requestingUser == null) throw new NotFoundException("User not found");
        if (requestingUser.Role == UserRole.Salesperson)
        {
            throw new InvalidStateException("You already are a salesperson");
        }
        
        ValidateStructure(requestDto);
        var currentRequests = await requestRepository.GetByUserIdAsync(requestingUser.Id, cancellationToken);

        if (currentRequests.Any(req => (DateTimeOffset.UtcNow - req.CreatedOn).Days < 30))
        {
            throw new InvalidStateException("The minimum time to send another request is 30 days");
        }
        var request = requestMapper.ToEntity(requestDto, requestingUser.Id);
        if (request.SellerType == SellerType.Individual)
        {
            request.BusinessField = null; //Remove this fields to avoid saving information that is not necessary for this seller type
            request.CompanyName = null;
        }

        return requestMapper.ToResponseDto(await requestRepository.SaveAsync(request, cancellationToken));
    }

    public async Task<IEnumerable<RequestResponseDto>> GetByFirebaseUidAsync(string uid, CancellationToken cancellationToken = default)
    {
        var requests = await requestRepository.GetByFirebaseUidAsync(uid, cancellationToken);
        return requests.Select(requestMapper.ToResponseDto);
    }

    public async Task<RequestResponseDto> GetByRequestId(Guid requestId, CancellationToken cancellationToken = default)
    {
        var request = await requestRepository.GetByIdAsync(requestId, cancellationToken);
        if (request == null) throw new NotFoundException("Request not found");

        return requestMapper.ToResponseDto(request);
    }

    public async Task<RequestResponseDto> UpdateState(Guid requestId, UpdateStatusRequestDto statusDto, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(statusDto.Status))
        {
            throw new InvalidStructureException(
                "Invalid status. Valid values: Accepted, Rejected");
        }
        
        if (statusDto.Status is RequestStatus.Pending)
            throw new InvalidStateException("Invalid status. You cannot update a status to pending");
        
        var request = await requestRepository.GetByIdAsync(requestId, cancellationToken);
        if (request is null) throw new NotFoundException("request not found");

        if (request.Status != RequestStatus.Pending) throw new InvalidStateException("Request already evaluated");
        
        request.Status = statusDto.Status;
        if (request.Status is RequestStatus.Accepted)
        {
            var salesperson = salespersonMapper.FromRequestToEntity(request);
            await salespersonRepository.SaveAsync(salesperson, cancellationToken);

            var user = await userRepository.UpdateRoleAsync(
                request.UserId,
                UserRole.Salesperson,
                cancellationToken);
            if (user is null) throw new NotFoundException("User not found");

            await roleService.AssignNewRolesAsync(
                user.FirebaseUid,
                [UserRole.Salesperson],
                cancellationToken);

            await emailService.SendNotificationEmailAsync(
                user.Email, 
                EmailTemplates.GetAcceptedRequestSubject(),
                EmailTemplates.GetAcceptedRequestBody(), 
                cancellationToken);
        }
        else
        {
            var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken);
            if (user is null) throw new NotFoundException("User not found");
            await emailService.SendNotificationEmailAsync(
                user.Email, 
                EmailTemplates.GetRejectedRequestSubject(),
                EmailTemplates.GetRejectedRequestBody(), 
                cancellationToken);
        }
        return requestMapper.ToResponseDto(await requestRepository.UpdateStateAsync(request, cancellationToken));
    }

    public async Task<ICollection<RequestResponseDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var requests = await requestRepository.GetAllAsync(cancellationToken);
        return requests.Select(requestMapper.ToResponseDto).ToList();
    }

    public async Task<PagedResponse<RequestResponseDto>> GetByPaginationAsync(
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            throw new InvalidStructureException("PageNumber must be greater than or equal to 1");

        if (pageSize is < 1 or > MaxPageSize)
            throw new InvalidStructureException($"PageSize must be between 1 and {MaxPageSize}");

        var requests = await requestRepository.GetByPagination(pageNumber, pageSize, cancellationToken);
        var totalItems = await requestRepository.CountAsync(cancellationToken);

        return new PagedResponse<RequestResponseDto>
        {
            Items = requests.Select(requestMapper.ToResponseDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    private void ValidateStructure(CreateRequestDto request)
    {
        if (request.SellerType == null) throw new InvalidStructureException("Invalid SellerType value. Valid values: Individual - Company");

        if (request.SellerType == SellerType.Company)
        {
            if (string.IsNullOrWhiteSpace(request.CompanyName)) throw new InvalidStructureException("CompanyName is mandatory for companies");
            if (string.IsNullOrWhiteSpace(request.BusinessField)) throw new InvalidStructureException("BusinessField is mandatory for companies");
        }
    }
}
