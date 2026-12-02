using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.domain.repository;

public interface IUserRepository
{
    Task<QatuUser> SaveAsync(QatuUser user, CancellationToken cancellationToken = default);
    Task<QatuUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);
    Task<QatuUser?> GetByFirebaseUid(string uid, CancellationToken cancellationToken = default);
    Task<QatuUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<QatuUser?> UpdateRoleAsync(Guid userId, UserRole role, CancellationToken cancellationToken = default);
}
