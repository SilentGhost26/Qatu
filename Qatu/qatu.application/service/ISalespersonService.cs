using qatu.application.dto;

namespace qatu.application.service;

public interface ISalespersonService
{
    Task<SalespersonResponseDto> GetSalespersonByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<SalespersonResponseDto> GetSalespersonByFirebaseIdAsync(string uid,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<SalespersonResponseDto>> GetByPaginationAsync(int pageNumber, int pageSize,
        CancellationToken cancellationToken = default);
}