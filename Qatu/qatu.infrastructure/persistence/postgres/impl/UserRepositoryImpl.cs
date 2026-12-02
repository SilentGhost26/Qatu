using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.persistence.postgres.impl;
/// <summary>
/// Represents the repository pattern for the data access logic of users
/// </summary>
/// <param name="dbContext"></param> context of the database
public class UserRepositoryImpl(QatuDbContext dbContext) : IUserRepository
{
    /// <summary>
    /// Save a user in the database
    /// </summary>
    /// <param name="user"></param> User that will be saved
    /// <param name="cancellationToken"></param>
    /// <returns>The saved user</returns>
    public async Task<QatuUser> SaveAsync(QatuUser user, CancellationToken cancellationToken = default)
    {
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }

    /// <summary>
    /// Get a user by his email
    /// </summary>
    /// <param name="email"></param> email that will be used to get the user
    /// <param name="cancellationToken"></param>
    /// <returns>the user that matches with the email. It also can be null if there's no matches</returns>
    public async Task<QatuUser?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users.FirstOrDefaultAsync(user => user.Email == email && !user.Deleted, cancellationToken);
    }

    /// <summary>
    /// Get a user by his firebase uid
    /// </summary>
    /// <param name="uid"></param> uid that will be used to get the user
    /// <param name="cancellationToken"></param>
    /// <returns>the user that matches with the uid. It also can be null if there's no matches</returns>
    public async Task<QatuUser?> GetByFirebaseUid(string uid, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users.FirstOrDefaultAsync(user => user.FirebaseUid == uid && !user.Deleted, cancellationToken);
    }

    public async Task<QatuUser?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await dbContext.Users.FirstOrDefaultAsync(user => user.Id == id && !user.Deleted, cancellationToken);
    }

    /// <summary>
    /// Updates the role stored for an active Qatu user.
    /// </summary>
    /// <param name="userId"></param> Identifier of the user whose role will be changed.
    /// <param name="role"></param> New role assigned to the user.
    /// <param name="cancellationToken"></param>
    /// <returns>The updated user, or null when no active user matches the identifier.</returns>
    public async Task<QatuUser?> UpdateRoleAsync(
        Guid userId,
        UserRole role,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.Users.FirstOrDefaultAsync(
            candidate => candidate.Id == userId && !candidate.Deleted,
            cancellationToken);

        if (user is null)
        {
            return null;
        }

        user.Role = role;
        await dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }
}
