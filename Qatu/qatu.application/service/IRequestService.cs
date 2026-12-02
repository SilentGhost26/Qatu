using qatu.application.dto;
using Qatu.Domain.Enums;

namespace qatu.application.service;

public interface IRequestService
{
    Task<RequestResponseDto> SaveRequestAsync(CreateRequestDto requestDto, string firebaseUid, CancellationToken cancellationToken = default);
    Task<IEnumerable<RequestResponseDto>> GetByFirebaseUidAsync(string uid, CancellationToken cancellationToken = default);
    Task<RequestResponseDto> GetByRequestId(Guid requestId, CancellationToken cancellationToken = default);
    Task<RequestResponseDto> UpdateState(Guid requestId, UpdateStatusRequestDto statusDto, CancellationToken cancellationToken = default);
    Task<ICollection<RequestResponseDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PagedResponse<RequestResponseDto>> GetByPaginationAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
}
