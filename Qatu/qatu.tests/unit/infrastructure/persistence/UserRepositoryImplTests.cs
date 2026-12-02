using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class UserRepositoryImplTests
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>().UseInMemoryDatabase(_databaseName).Options);

    [Fact]
    public async Task SaveAsync_PersistsUserWithGeneratedIdAuditDateAndDefaultRole()
    {
        await using (var context = CreateContext())
        {
            var repository = new UserRepositoryImpl(context);
            var user = NewUser("uid-save");

            var saved = await repository.SaveAsync(user);

            Assert.Same(user, saved);
            Assert.NotEqual(Guid.Empty, saved.Id);
            Assert.NotEqual(default, saved.CreatedOn);
        }

        await using var verify = CreateContext();
        var stored = await verify.Users.SingleAsync();
        Assert.Equal("uid-save", stored.FirebaseUid);
        Assert.Equal(UserRole.Customer, stored.Role);
        Assert.False(stored.Deleted);
    }

    [Fact]
    public async Task GetByEmailAsync_WhenActiveUserMatches_ReturnsUser()
    {
        var seeded = await SeedAsync("uid-email");
        await using var context = CreateContext();

        var result = await new UserRepositoryImpl(context).GetByEmailAsync("uid-email@test.com");

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
    }

    [Fact]
    public async Task GetByEmailAsync_WhenUserIsSoftDeletedOrUnknown_ReturnsNull()
    {
        await SeedAsync("uid-deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new UserRepositoryImpl(context);

        Assert.Null(await repository.GetByEmailAsync("uid-deleted@test.com"));
        Assert.Null(await repository.GetByEmailAsync("nobody@test.com"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UID-EMAIL@TEST.COM")]
    public async Task GetByEmailAsync_WithEmptyOrDifferentlyCasedEmail_ReturnsNull(string email)
    {
        await SeedAsync("uid-email");
        await using var context = CreateContext();

        Assert.Null(await new UserRepositoryImpl(context).GetByEmailAsync(email));
    }

    [Fact]
    public async Task GetByFirebaseUid_WhenActiveUserMatches_ReturnsUser()
    {
        var seeded = await SeedAsync("uid-firebase");
        await using var context = CreateContext();

        var result = await new UserRepositoryImpl(context).GetByFirebaseUid("uid-firebase");

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
    }

    [Fact]
    public async Task GetByFirebaseUid_WhenUserIsSoftDeletedOrUnknown_ReturnsNull()
    {
        await SeedAsync("uid-deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new UserRepositoryImpl(context);

        Assert.Null(await repository.GetByFirebaseUid("uid-deleted"));
        Assert.Null(await repository.GetByFirebaseUid("uid-unknown"));
    }

    [Fact]
    public async Task GetByIdAsync_WhenActiveUserMatches_ReturnsUser()
    {
        var seeded = await SeedAsync("uid-id");
        await using var context = CreateContext();

        var result = await new UserRepositoryImpl(context).GetByIdAsync(seeded.Id);

        Assert.NotNull(result);
        Assert.Equal("uid-id", result.FirebaseUid);
    }

    [Fact]
    public async Task GetByIdAsync_WhenUserIsSoftDeletedOrUnknown_ReturnsNull()
    {
        var deleted = await SeedAsync("uid-deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new UserRepositoryImpl(context);

        Assert.Null(await repository.GetByIdAsync(deleted.Id));
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Salesperson)]
    public async Task UpdateRoleAsync_WhenRoleChanges_PersistsRoleAndSetsEditedOn(UserRole newRole)
    {
        var seeded = await SeedAsync("uid-role");
        await using (var context = CreateContext())
        {
            var result = await new UserRepositoryImpl(context).UpdateRoleAsync(seeded.Id, newRole);

            Assert.NotNull(result);
            Assert.Equal(newRole, result.Role);
        }

        await using var verify = CreateContext();
        var stored = await verify.Users.SingleAsync(user => user.Id == seeded.Id);
        Assert.Equal(newRole, stored.Role);
        Assert.NotNull(stored.EditedOn);
        Assert.Equal(seeded.CreatedOn, stored.CreatedOn);
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenRoleIsUnchanged_ReturnsUserWithoutSettingEditedOn()
    {
        var seeded = await SeedAsync("uid-same-role");
        await using (var context = CreateContext())
        {
            var result = await new UserRepositoryImpl(context).UpdateRoleAsync(seeded.Id, UserRole.Customer);

            Assert.NotNull(result);
            Assert.Equal(UserRole.Customer, result.Role);
        }

        await using var verify = CreateContext();
        var stored = await verify.Users.SingleAsync(user => user.Id == seeded.Id);
        Assert.Equal(UserRole.Customer, stored.Role);
        Assert.Null(stored.EditedOn);
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenUserDoesNotExist_ReturnsNullAndPersistsNothing()
    {
        var seeded = await SeedAsync("uid-untouched");
        await using (var context = CreateContext())
        {
            var result = await new UserRepositoryImpl(context).UpdateRoleAsync(Guid.NewGuid(), UserRole.Admin);

            Assert.Null(result);
        }

        await using var verify = CreateContext();
        var stored = await verify.Users.SingleAsync(user => user.Id == seeded.Id);
        Assert.Equal(UserRole.Customer, stored.Role);
        Assert.Null(stored.EditedOn);
    }

    [Fact]
    public async Task UpdateRoleAsync_WhenUserIsSoftDeleted_ReturnsNullAndKeepsRole()
    {
        var deleted = await SeedAsync("uid-deleted-role", deleted: true);
        await using (var context = CreateContext())
        {
            var result = await new UserRepositoryImpl(context).UpdateRoleAsync(deleted.Id, UserRole.Admin);

            Assert.Null(result);
        }

        await using var verify = CreateContext();
        var stored = await verify.Users.SingleAsync(user => user.Id == deleted.Id);
        Assert.Equal(UserRole.Customer, stored.Role);
    }

    [Fact]
    public async Task GetByIdAsync_WhenCancellationIsRequested_ThrowsOperationCanceledException()
    {
        var seeded = await SeedAsync("uid-cancel");
        await using var context = CreateContext();
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new UserRepositoryImpl(context).GetByIdAsync(seeded.Id, cancellation.Token));
    }

    private async Task<QatuUser> SeedAsync(string firebaseUid, bool deleted = false)
    {
        await using var context = CreateContext();
        var user = NewUser(firebaseUid);
        user.Deleted = deleted;
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static QatuUser NewUser(string firebaseUid) => new()
    {
        Id = Guid.NewGuid(),
        FirebaseUid = firebaseUid,
        Username = $"user-{firebaseUid}",
        Name = "Test User",
        Email = $"{firebaseUid}@test.com"
    };
}