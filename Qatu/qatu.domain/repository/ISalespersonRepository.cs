using Qatu.Domain.Entities;

namespace qatu.domain.repository;

public interface ISalespersonRepository
{
    Task<QatuSalesperson> SaveAsync(QatuSalesperson salesperson, CancellationToken cancellationToken = default);
    Task<QatuSalesperson?> GetByIdAsync(Guid salespersonId, CancellationToken cancellationToken = default);
    Task<QatuSalesperson?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<ICollection<QatuSalesperson>> GetAll(CancellationToken cancellationToken = default);
    Task<ICollection<QatuSalesperson>> GetByPaginationAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
    Task<QatuSalesperson?> GetByFirebaseIdAsync(string firebaseId, CancellationToken cancellationToken = default);
    Task<int> CountAsync(CancellationToken cancellationToken = default);
}