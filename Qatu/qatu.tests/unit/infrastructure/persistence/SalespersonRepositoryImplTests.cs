using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class SalespersonRepositoryImplTests
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>().UseInMemoryDatabase(_databaseName).Options);

    [Fact]
    public async Task SaveAsync_PersistsSalespersonWithGeneratedIdAndAuditDate()
    {
        var user = CreateUser("uid-save");
        await using (var context = CreateContext())
        {
            var repository = new SalespersonRepositoryImpl(context);
            var salesperson = new QatuSalesperson
            {
                UserId = user.Id,
                User = user,
                SellerType = SellerType.Individual,
                Address = "Calle Test 1"
            };

            var saved = await repository.SaveAsync(salesperson);

            Assert.Same(salesperson, saved);
            Assert.NotEqual(Guid.Empty, saved.Id);
            Assert.NotEqual(default, saved.CreatedOn);
        }

        await using var verify = CreateContext();
        var stored = await verify.Salespersons.SingleAsync();
        Assert.Equal("Calle Test 1", stored.Address);
        Assert.Equal(user.Id, stored.UserId);
    }

    [Fact]
    public async Task GetByIdAsync_WhenActive_ReturnsSalespersonWithUser()
    {
        var seeded = await SeedAsync("uid-1");
        await using var context = CreateContext();

        var result = await new SalespersonRepositoryImpl(context).GetByIdAsync(seeded.Id);

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
        Assert.NotNull(result.User);
        Assert.Equal("user-uid-1", result.User.Username);
    }

    [Fact]
    public async Task GetByIdAsync_WhenSoftDeletedOrUnknown_ReturnsNull()
    {
        var deleted = await SeedAsync("uid-deleted", salespersonDeleted: true);
        await using var context = CreateContext();
        var repository = new SalespersonRepositoryImpl(context);

        Assert.Null(await repository.GetByIdAsync(deleted.Id));
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetByUserIdAsync_WhenActive_ReturnsSalesperson()
    {
        var seeded = await SeedAsync("uid-2");
        await using var context = CreateContext();

        var result = await new SalespersonRepositoryImpl(context).GetByUserIdAsync(seeded.UserId);

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
    }

    [Fact]
    public async Task GetByUserIdAsync_WhenSoftDeletedOrUnknown_ReturnsNull()
    {
        var deleted = await SeedAsync("uid-deleted", salespersonDeleted: true);
        await using var context = CreateContext();
        var repository = new SalespersonRepositoryImpl(context);

        Assert.Null(await repository.GetByUserIdAsync(deleted.UserId));
        Assert.Null(await repository.GetByUserIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetAll_ExcludesSoftDeletedAndOrdersById()
    {
        var first = await SeedAsync("uid-a");
        var second = await SeedAsync("uid-b");
        await SeedAsync("uid-c", salespersonDeleted: true);
        await using var context = CreateContext();

        var result = await new SalespersonRepositoryImpl(context).GetAll();

        var expected = new[] { first.Id, second.Id }.OrderBy(id => id).ToList();
        Assert.Equal(expected, result.Select(value => value.Id).ToList());
        Assert.All(result, value => Assert.NotNull(value.User));
    }

    [Fact]
    public async Task GetByPaginationAsync_ReturnsRequestedPageInStableOrder()
    {
        var ids = new List<Guid>();
        for (var index = 0; index < 5; index++)
            ids.Add((await SeedAsync($"uid-page-{index}")).Id);
        await SeedAsync("uid-page-deleted", salespersonDeleted: true);
        await using var context = CreateContext();
        var repository = new SalespersonRepositoryImpl(context);

        var secondPage = await repository.GetByPaginationAsync(2, 2);
        var lastPage = await repository.GetByPaginationAsync(3, 2);
        var beyondRange = await repository.GetByPaginationAsync(4, 2);

        var ordered = ids.OrderBy(id => id).ToList();
        Assert.Equal(ordered.Skip(2).Take(2), secondPage.Select(value => value.Id));
        Assert.Equal(ordered.Skip(4).Take(2), lastPage.Select(value => value.Id));
        Assert.Empty(beyondRange);
    }

    [Fact]
    public async Task GetByFirebaseIdAsync_WhenSalespersonAndUserAreActive_ReturnsSalesperson()
    {
        var seeded = await SeedAsync("uid-firebase");
        await using var context = CreateContext();

        var result = await new SalespersonRepositoryImpl(context).GetByFirebaseIdAsync("uid-firebase");

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
        Assert.Equal("uid-firebase", result.User.FirebaseUid);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task GetByFirebaseIdAsync_WhenSalespersonOrUserIsSoftDeleted_ReturnsNull(
        bool salespersonDeleted, bool userDeleted)
    {
        await SeedAsync("uid-soft-deleted", salespersonDeleted, userDeleted);
        await using var context = CreateContext();

        var result = await new SalespersonRepositoryImpl(context).GetByFirebaseIdAsync("uid-soft-deleted");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetByFirebaseIdAsync_WhenUidDoesNotExist_ReturnsNull()
    {
        await SeedAsync("uid-existing");
        await using var context = CreateContext();

        Assert.Null(await new SalespersonRepositoryImpl(context).GetByFirebaseIdAsync("uid-other"));
    }

    [Fact]
    public async Task CountAsync_CountsOnlyActiveSalespersons()
    {
        await SeedAsync("uid-1");
        await SeedAsync("uid-2");
        await SeedAsync("uid-3", salespersonDeleted: true);
        await using var context = CreateContext();

        Assert.Equal(2, await new SalespersonRepositoryImpl(context).CountAsync());
    }

    [Fact]
    public async Task CountAsync_WhenThereAreNoSalespersons_ReturnsZero()
    {
        await using var context = CreateContext();

        Assert.Equal(0, await new SalespersonRepositoryImpl(context).CountAsync());
    }

    [Fact]
    public async Task GetByIdAsync_WhenCancellationIsRequested_ThrowsOperationCanceledException()
    {
        var seeded = await SeedAsync("uid-cancel");
        await using var context = CreateContext();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new SalespersonRepositoryImpl(context).GetByIdAsync(seeded.Id, cancellation.Token));
    }

    private async Task<QatuSalesperson> SeedAsync(
        string firebaseUid, bool salespersonDeleted = false, bool userDeleted = false)
    {
        await using var context = CreateContext();
        var user = CreateUser(firebaseUid);
        user.Deleted = userDeleted;
        var salesperson = new QatuSalesperson
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            SellerType = SellerType.Individual,
            Address = "Calle Test 1",
            Deleted = salespersonDeleted
        };
        context.Salespersons.Add(salesperson);
        await context.SaveChangesAsync();
        return salesperson;
    }

    private static QatuUser CreateUser(string firebaseUid) => new()
    {
        Id = Guid.NewGuid(),
        FirebaseUid = firebaseUid,
        Username = $"user-{firebaseUid}",
        Name = "Test User",
        Email = $"{firebaseUid}@test.com"
    };
}