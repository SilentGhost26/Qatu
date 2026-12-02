using Qatu.Domain.Enums;

namespace qatu.application.service;

public interface IRoleService
{
    Task AssignNewRolesAsync(string id, UserRole[] roles, CancellationToken cancellationToken);
    Task AddNewRoleAsync(string id, UserRole role, CancellationToken cancellationToken);
}