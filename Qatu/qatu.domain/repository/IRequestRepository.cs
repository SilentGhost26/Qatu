using Qatu.Domain.Entities;

namespace qatu.domain.repository;

public interface IRequestRepository
{
    Task<QatuRequest> SaveAsync(QatuRequest request, CancellationToken cancellationToken = default);
    Task<IEnumerable<QatuRequest>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<IEnumerable<QatuRequest>> GetByFirebaseUidAsync(string uid, CancellationToken cancellationToken = default);
    Task<QatuRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<QatuRequest> UpdateStateAsync(QatuRequest request, CancellationToken cancellationToken = default);
    Task<ICollection<QatuRequest>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ICollection<QatuRequest>> GetByPagination(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}
