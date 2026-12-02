using Microsoft.EntityFrameworkCore;
using qatu.application.Exceptions;
using Qatu.Domain.Entities;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;

namespace qatu.infrastructure.persistence.postgres.impl;

/// <summary>
/// Represents the repository pattern for the data access logic of requests
/// </summary>
/// <param name="dbContext"></param> context of the database
public class RequestRepositoryImpl(QatuDbContext dbContext) : IRequestRepository
{
    /// <summary>
    /// Save a request in the database
    /// </summary>
    /// <param name="request"></param> information to be saved
    /// <param name="cancellationToken"></param>
    /// <returns>The saved request</returns>
    public async Task<QatuRequest> SaveAsync(QatuRequest request, CancellationToken cancellationToken = default)
    {
        dbContext.Requests.Add(request);
        await dbContext.SaveChangesAsync(cancellationToken);
        return request;
    }

    /// <summary>
    /// Get a collection of requests based on a userId
    /// </summary>
    /// <param name="userId"></param> The userId to find the requests
    /// <param name="cancellationToken"></param>
    /// <returns>an enumerable that contains requests</returns>
    public async Task<IEnumerable<QatuRequest>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Requests.Where(request => request.UserId == userId && !request.Deleted)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get a collection of requests based on a firebaseUid of a user
    /// </summary>
    /// <param name="uid"></param> The firebaseUid to find the requests
    /// <param name="cancellationToken"></param>
    /// <returns>an enumerable that contains requests</returns>
    public async Task<IEnumerable<QatuRequest>> GetByFirebaseUidAsync(string uid, CancellationToken cancellationToken = default)
    {
        return await dbContext.Requests.Where(request => request.User.FirebaseUid == uid && !request.Deleted)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get a request based on its id
    /// </summary>
    /// <param name="requestId"></param> The id to find the request
    /// <param name="cancellationToken"></param>
    /// <returns>The request that matches with the id. It also can be null</returns>
    public async Task<QatuRequest?> GetByIdAsync(Guid requestId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Requests.FirstOrDefaultAsync(request => request.Id == requestId && !request.Deleted,
            cancellationToken);
    }

    public async Task<QatuRequest> UpdateStateAsync(QatuRequest request, CancellationToken cancellationToken = default)
    {
        var dbRequest = await GetByIdAsync(request.Id, cancellationToken);
        if (dbRequest is null) throw new NotFoundException("request not found");
        dbRequest.Status = request.Status;

        await dbContext.SaveChangesAsync(cancellationToken);
        return dbRequest;
    }

    /// <summary>
    /// Get all the registered requests
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>A collection of requests</returns>
    public async Task<ICollection<QatuRequest>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.Requests.Where(request => !request.Deleted).ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get a group of requests using pagination
    /// </summary>
    /// <param name="pageNumber"></param> The page that will be searched
    /// <param name="pageSize"></param> The size of the page
    /// <param name="cancellationToken"></param>
    /// <returns>A collection of requests</returns>
    public async Task<ICollection<QatuRequest>> GetByPagination(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        return await dbContext.Requests.Where(request => !request.Deleted)
            .OrderByDescending(request => request.CreatedOn)
            .ThenByDescending(request => request.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Count all active requests.
    /// </summary>
    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return dbContext.Requests.CountAsync(request => !request.Deleted, cancellationToken);
    }
}
