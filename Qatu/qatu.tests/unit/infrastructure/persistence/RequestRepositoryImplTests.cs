using Microsoft.EntityFrameworkCore;
using qatu.application.Exceptions;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class RequestRepositoryImplTests
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .Options);

    [Fact]
    public async Task SaveAsync_PersistsRequestAndReturnsIt()
    {
        var user = await SeedUserAsync("uid-save");
        var request = NewRequest(user.Id);
        await using (var context = CreateContext())
        {
            var result = await new RequestRepositoryImpl(context).SaveAsync(request);

            Assert.Same(request, result);
        }

        await using var verify = CreateContext();
        var stored = await verify.Requests.SingleAsync();
        Assert.Equal(request.Id, stored.Id);
        Assert.Equal(RequestStatus.Pending, stored.Status);
        Assert.NotEqual(default, stored.CreatedOn);
    }

    [Fact]
    public async Task GetByUserIdAsync_ReturnsOnlyActiveRequestsOfThatUser()
    {
        var user = await SeedUserAsync("uid-a");
        var other = await SeedUserAsync("uid-b");
        var mine = await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id, deleted: true);
        await SeedRequestAsync(other.Id);
        await using var context = CreateContext();

        var result = await new RequestRepositoryImpl(context).GetByUserIdAsync(user.Id);

        Assert.Equal(mine.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_WhenUserHasNoRequests_ReturnsEmpty()
    {
        await using var context = CreateContext();

        Assert.Empty(await new RequestRepositoryImpl(context).GetByUserIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByFirebaseUidAsync_ReturnsOnlyActiveRequestsOfThatUser()
    {
        var user = await SeedUserAsync("uid-firebase");
        var other = await SeedUserAsync("uid-firebase-other");
        var mine = await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id, deleted: true);
        await SeedRequestAsync(other.Id);
        await using var context = CreateContext();

        var result = await new RequestRepositoryImpl(context).GetByFirebaseUidAsync("uid-firebase");

        Assert.Equal(mine.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByFirebaseUidAsync_WhenUidIsUnknown_ReturnsEmpty()
    {
        var user = await SeedUserAsync("uid-known");
        await SeedRequestAsync(user.Id);
        await using var context = CreateContext();

        Assert.Empty(await new RequestRepositoryImpl(context).GetByFirebaseUidAsync("uid-unknown"));
    }

    [Fact]
    public async Task GetByIdAsync_WhenRequestIsActive_ReturnsRequest()
    {
        var user = await SeedUserAsync("uid-get");
        var seeded = await SeedRequestAsync(user.Id);
        await using var context = CreateContext();

        var result = await new RequestRepositoryImpl(context).GetByIdAsync(seeded.Id);

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WhenRequestIsSoftDeletedOrUnknown_ReturnsNull()
    {
        var user = await SeedUserAsync("uid-get-null");
        var deleted = await SeedRequestAsync(user.Id, deleted: true);
        await using var context = CreateContext();
        var repository = new RequestRepositoryImpl(context);

        Assert.Null(await repository.GetByIdAsync(deleted.Id));
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(RequestStatus.Accepted)]
    [InlineData(RequestStatus.Rejected)]
    public async Task UpdateStateAsync_WhenRequestExists_PersistsNewStatus(RequestStatus newStatus)
    {
        var user = await SeedUserAsync("uid-update");
        var seeded = await SeedRequestAsync(user.Id);
        await using (var context = CreateContext())
        {
            var result = await new RequestRepositoryImpl(context)
                .UpdateStateAsync(new QatuRequest { Id = seeded.Id, Address = "address test", Status = newStatus });

            Assert.Equal(seeded.Id, result.Id);
            Assert.Equal(newStatus, result.Status);
        }

        await using var verify = CreateContext();
        Assert.Equal(newStatus, (await verify.Requests.SingleAsync()).Status);
    }

    [Fact]
    public async Task UpdateStateAsync_WhenRequestDoesNotExist_ThrowsNotFoundException()
    {
        await using var context = CreateContext();

        var exception = await Assert.ThrowsAsync<NotFoundException>(() =>
            new RequestRepositoryImpl(context)
                .UpdateStateAsync(new QatuRequest {
                    Id = Guid.NewGuid(),
                    Address = "address test",
                    Status = RequestStatus.Accepted
                }));

        Assert.Contains("request not found", exception.Message);
    }

    [Fact]
    public async Task UpdateStateAsync_WhenRequestIsSoftDeleted_ThrowsNotFoundAndKeepsStatus()
    {
        var user = await SeedUserAsync("uid-update-deleted");
        var seeded = await SeedRequestAsync(user.Id, deleted: true);
        await using (var context = CreateContext())
        {
            await Assert.ThrowsAsync<NotFoundException>(() =>
                new RequestRepositoryImpl(context)
                    .UpdateStateAsync(new QatuRequest{
                        Id = seeded.Id,
                        Address = "address test",
                        Status = RequestStatus.Accepted
                    }));
        }

        await using var verify = CreateContext();
        Assert.Equal(RequestStatus.Pending, (await verify.Requests.SingleAsync()).Status);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsOnlyActiveRequests()
    {
        var user = await SeedUserAsync("uid-all");
        var first = await SeedRequestAsync(user.Id);
        var second = await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id, deleted: true);
        await using var context = CreateContext();

        var result = await new RequestRepositoryImpl(context).GetAllAsync();

        Assert.Equal(2, result.Count);
        Assert.Contains(result, request => request.Id == first.Id);
        Assert.Contains(result, request => request.Id == second.Id);
    }

    [Fact]
    public async Task GetByPagination_ReturnsNewestFirstAndSplitsIntoPages()
    {
        var user = await SeedUserAsync("uid-page");
        var oldest = await SeedRequestAsync(user.Id);
        await Task.Delay(20);
        var middle = await SeedRequestAsync(user.Id);
        await Task.Delay(20);
        var newest = await SeedRequestAsync(user.Id);
        await using var context = CreateContext();
        var repository = new RequestRepositoryImpl(context);

        var firstPage = await repository.GetByPagination(1, 2);
        var secondPage = await repository.GetByPagination(2, 2);

        Assert.Equal(new[] { newest.Id, middle.Id }, firstPage.Select(request => request.Id));
        Assert.Equal(oldest.Id, Assert.Single(secondPage).Id);
    }

    [Fact]
    public async Task GetByPagination_ExcludesSoftDeletedRequests()
    {
        var user = await SeedUserAsync("uid-page-deleted");
        var active = await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id, deleted: true);
        await using var context = CreateContext();

        var result = await new RequestRepositoryImpl(context).GetByPagination(1, 10);

        Assert.Equal(active.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task GetByPagination_WhenPageIsBeyondTheData_ReturnsEmpty()
    {
        var user = await SeedUserAsync("uid-page-empty");
        await SeedRequestAsync(user.Id);
        await using var context = CreateContext();

        Assert.Empty(await new RequestRepositoryImpl(context).GetByPagination(5, 10));
    }

    [Fact]
    public async Task CountAsync_CountsOnlyActiveRequests()
    {
        var user = await SeedUserAsync("uid-count");
        await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id);
        await SeedRequestAsync(user.Id, deleted: true);
        await using var context = CreateContext();

        Assert.Equal(2, await new RequestRepositoryImpl(context).CountAsync());
    }

    [Fact]
    public async Task CountAsync_WhenThereAreNoRequests_ReturnsZero()
    {
        await using var context = CreateContext();

        Assert.Equal(0, await new RequestRepositoryImpl(context).CountAsync());
    }

    private async Task<QatuUser> SeedUserAsync(string firebaseUid)
    {
        await using var context = CreateContext();
        var user = new QatuUser
        {
            Id = Guid.NewGuid(),
            FirebaseUid = firebaseUid,
            Username = $"user-{firebaseUid}",
            Name = "Test User",
            Email = $"{firebaseUid}@test.com"
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private async Task<QatuRequest> SeedRequestAsync(Guid userId, bool deleted = false)
    {
        await using var context = CreateContext();
        var request = NewRequest(userId);
        request.Deleted = deleted;
        context.Requests.Add(request);
        await context.SaveChangesAsync();
        return request;
    }

    private static QatuRequest NewRequest(Guid userId) => new()
    {
        Id = Guid.NewGuid(),
        UserId = userId,
        Address = "address test",
        Status = RequestStatus.Pending
    };
}