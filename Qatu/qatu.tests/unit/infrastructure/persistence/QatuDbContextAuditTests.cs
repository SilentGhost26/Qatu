using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace qatu.tests.unit.infrastructure.persistence;

public class QatuDbContextAuditTests
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>().UseInMemoryDatabase(_databaseName).Options);

    [Fact]
    public async Task SaveChangesAsync_WhenEntityIsAdded_SetsUtcCreatedOnAndClearsEditedOn()
    {
        await using var context = CreateContext();
        var cart = new Cart { OwnerId = Guid.NewGuid(), EditedOn = DateTimeOffset.UtcNow.AddDays(-1) };
        context.Carts.Add(cart);
        var before = DateTimeOffset.UtcNow;

        await context.SaveChangesAsync();

        Assert.InRange(cart.CreatedOn, before, DateTimeOffset.UtcNow);
        Assert.Equal(TimeSpan.Zero, cart.CreatedOn.Offset);
        Assert.Null(cart.EditedOn);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenAddedWithPresetCreatedOn_OverridesWithCurrentTime()
    {
        await using var context = CreateContext();
        var cart = new Cart { OwnerId = Guid.NewGuid(), CreatedOn = new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero) };
        context.Carts.Add(cart);

        await context.SaveChangesAsync();

        Assert.True(cart.CreatedOn > new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public async Task SaveChangesAsync_WhenEntityIsModified_SetsEditedOnAndKeepsStoredCreatedOn()
    {
        var cartId = Guid.NewGuid();
        DateTimeOffset originalCreatedOn;
        await using (var seed = CreateContext())
        {
            var cart = new Cart { Id = cartId, OwnerId = Guid.NewGuid() };
            seed.Carts.Add(cart);
            await seed.SaveChangesAsync();
            originalCreatedOn = cart.CreatedOn;
        }

        await using (var update = CreateContext())
        {
            var cart = await update.Carts.SingleAsync(value => value.Id == cartId);
            cart.Deleted = true;
            cart.CreatedOn = DateTimeOffset.MinValue;
            await update.SaveChangesAsync();
        }

        await using var verify = CreateContext();
        var stored = await verify.Carts.SingleAsync(value => value.Id == cartId);
        Assert.Equal(originalCreatedOn, stored.CreatedOn);
        Assert.NotNull(stored.EditedOn);
        Assert.True(stored.EditedOn >= originalCreatedOn);
        Assert.True(stored.Deleted);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenEntityIsUnchanged_DoesNotSetEditedOn()
    {
        var cartId = Guid.NewGuid();
        await using (var seed = CreateContext())
        {
            seed.Carts.Add(new Cart { Id = cartId, OwnerId = Guid.NewGuid() });
            await seed.SaveChangesAsync();
        }

        await using var context = CreateContext();
        var cart = await context.Carts.SingleAsync(value => value.Id == cartId);
        await context.SaveChangesAsync();

        Assert.Null(cart.EditedOn);
    }

    [Fact]
    public void SaveChanges_WhenEntityIsAdded_AppliesAuditTimestampsSynchronously()
    {
        using var context = CreateContext();
        var cart = new Cart { OwnerId = Guid.NewGuid() };
        context.Carts.Add(cart);
        var before = DateTimeOffset.UtcNow;

        context.SaveChanges();

        Assert.InRange(cart.CreatedOn, before, DateTimeOffset.UtcNow);
        Assert.Null(cart.EditedOn);
    }

    [Fact]
    public void Model_EnforcesUniquenessOnUserAndSalespersonIdentity()
    {
        using var context = CreateContext();

        Assert.True(HasUniqueIndexOn<QatuUser>(context, "FirebaseUid"));
        Assert.True(HasUniqueIndexOn<QatuUser>(context, "Username"));
        Assert.True(HasUniqueIndexOn<QatuSalesperson>(context, "UserId"));
        Assert.True(HasUniqueIndexOn<Product>(context, "ProductCode"));
        Assert.True(HasUniqueIndexOn<QatuOrder>(context, "CartId"));
    }

    [Fact]
    public void Model_RestrictsOneActiveCartPerOwner()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;

        var index = model.FindEntityType(typeof(Cart))!
            .GetIndexes()
            .Single(value => value.Name == "IX_Carts_ActiveOwnerId");

        Assert.True(index.IsUnique);
        Assert.Equal("NOT \"Deleted\" AND NOT \"IsCheckedOut\"", index.GetFilter());
    }

    [Fact]
    public void Model_ConfiguresSalespersonColumnRules()
    {
        using var context = CreateContext();
        var entity = context.Model.FindEntityType(typeof(QatuSalesperson))!;

        Assert.Equal(240, entity.FindProperty(nameof(QatuSalesperson.Address))!.GetMaxLength());
        Assert.Equal(128, entity.FindProperty(nameof(QatuSalesperson.CompanyName))!.GetMaxLength());
        Assert.Equal(100, entity.FindProperty(nameof(QatuSalesperson.BusinessField))!.GetMaxLength());
        Assert.Equal(typeof(string), entity.FindProperty(nameof(QatuSalesperson.SellerType))!.GetProviderClrType());
        Assert.False(entity.FindProperty(nameof(QatuSalesperson.Address))!.IsNullable);
    }

    private static bool HasUniqueIndexOn<TEntity>(QatuDbContext context, string propertyName) =>
        context.Model.FindEntityType(typeof(TEntity))!
            .GetIndexes()
            .Any(index => index.IsUnique &&
                          index.Properties.Select(property => property.Name).SequenceEqual(new[] { propertyName }));
}