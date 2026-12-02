using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.persistence.postgres.impl;

public class SalespersonRepositoryImpl(QatuDbContext dbContext) : ISalespersonRepository
{
    /// <summary>
    /// Save a salesperson in the db
    /// </summary>
    /// <param name="salesperson"></param> Information to be saved
    /// <param name="cancellationToken"></param>
    /// <returns>the saved salesperson</returns>
    public async Task<QatuSalesperson> SaveAsync(QatuSalesperson salesperson, CancellationToken cancellationToken = default)
    {
        dbContext.Salespersons.Add(salesperson);
        await dbContext.SaveChangesAsync(cancellationToken);
        return salesperson;
    }

    /// <summary>
    /// Get a salesperson by its Id
    /// </summary>
    /// <param name="salespersonId"></param> Id of the salesperson
    /// <param name="cancellationToken"></param>
    /// <returns>A salesperson that matches with the id</returns>
    public async Task<QatuSalesperson?> GetByIdAsync(Guid salespersonId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Salespersons
            .Include(salesperson => salesperson.User)
            .FirstOrDefaultAsync(salesperson =>
                salesperson.Id == salespersonId && !salesperson.Deleted,
                cancellationToken);
    }

    /// <summary>
    /// Get a salesperson by its userId
    /// </summary>
    /// <param name="userId"></param> userId of the salesperson
    /// <param name="cancellationToken"></param>
    /// <returns>A salesperson that matches with the id</returns>
    public async Task<QatuSalesperson?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Salespersons
            .Include(salesperson => salesperson.User)
            .FirstOrDefaultAsync(salesperson =>
                salesperson.UserId == userId && !salesperson.Deleted,
                cancellationToken);
    }

    /// <summary>
    /// Get all the registered salesperson
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>A collection of salespersons</returns>
    public async Task<ICollection<QatuSalesperson>> GetAll(CancellationToken cancellationToken = default)
    {
        return await dbContext.Salespersons
            .AsNoTracking()
            .Include(salesperson => salesperson.User)
            .Where(salesperson => !salesperson.Deleted)
            .OrderBy(salesperson => salesperson.Id)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get a group of salespersons using pagination
    /// </summary>
    /// <param name="pageNumber"></param> The page that will be searched
    /// <param name="pageSize"></param> The size of the page
    /// <param name="cancellationToken"></param>
    /// <returns>A collection of salespersons</returns>
    public async Task<ICollection<QatuSalesperson>> GetByPaginationAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        return await dbContext.Salespersons
            .AsNoTracking()
            .Include(salesperson => salesperson.User)
            .Where(salesperson => !salesperson.Deleted)
            .OrderBy(salesperson => salesperson.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<QatuSalesperson?> GetByFirebaseIdAsync(string firebaseId, CancellationToken cancellationToken = default)
    {
        return dbContext.Salespersons
            .AsNoTracking()
            .Include(salesperson => salesperson.User)
            .FirstOrDefaultAsync(
                salesperson =>
                    !salesperson.Deleted &&
                    !salesperson.User.Deleted &&
                    salesperson.User.FirebaseUid == firebaseId,
                cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.Salespersons.Where(sp => !sp.Deleted).CountAsync(cancellationToken);
    }
}
