using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using qatu.application.Exceptions;
using Qatu.Domain.Entities;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class CartRepositoryImplTests
{
    private const string ActiveCartIndex = "IX_Carts_ActiveOwnerId";
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext(params IInterceptor[] interceptors) =>
        new(new DbContextOptionsBuilder<QatuDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .AddInterceptors(interceptors)
            .Options);

    [Fact]
    public async Task GetByOwnerAsync_WhenCartBelongsToActiveOwner_ReturnsCartWithOwnerItemsProductsAndOrder()
    {
        var user = await SeedUserAsync("uid-cart");
        var seeded = await SeedCartAsync(user.Id,
            cart => cart.Order = new QatuOrder { CartId = cart.Id, Total = 12.5m });
        await using var context = CreateContext();

        var result = await new CartRepositoryImpl(context).GetByOwnerAsync(seeded.Id, "uid-cart");

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
        Assert.Equal("uid-cart", result.Owner.FirebaseUid);
        Assert.NotNull(result.Order);
        var item = Assert.Single(result.Items);
        Assert.NotNull(item.Product);
        Assert.Equal("Test product", item.Product.ProductName);
    }

    [Fact]
    public async Task GetByOwnerAsync_WhenFirebaseUidBelongsToAnotherUser_ReturnsNull()
    {
        var user = await SeedUserAsync("uid-owner");
        var seeded = await SeedCartAsync(user.Id);
        await using var context = CreateContext();

        Assert.Null(await new CartRepositoryImpl(context).GetByOwnerAsync(seeded.Id, "uid-intruder"));
    }

    [Fact]
    public async Task GetByOwnerAsync_WhenCartDoesNotExist_ReturnsNull()
    {
        await SeedUserAsync("uid-owner");
        await using var context = CreateContext();

        Assert.Null(await new CartRepositoryImpl(context).GetByOwnerAsync(Guid.NewGuid(), "uid-owner"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task GetByOwnerAsync_WhenCartOrOwnerIsSoftDeleted_ReturnsNull(bool cartDeleted, bool ownerDeleted)
    {
        var user = await SeedUserAsync("uid-soft", ownerDeleted);
        var seeded = await SeedCartAsync(user.Id, cart => cart.Deleted = cartDeleted);
        await using var context = CreateContext();

        Assert.Null(await new CartRepositoryImpl(context).GetByOwnerAsync(seeded.Id, "uid-soft"));
    }

    [Fact]
    public async Task GetOwnerIdAsync_WhenUserIsActive_ReturnsUserId()
    {
        var user = await SeedUserAsync("uid-owner-id");
        await using var context = CreateContext();

        Assert.Equal(user.Id, await new CartRepositoryImpl(context).GetOwnerIdAsync("uid-owner-id"));
    }

    [Fact]
    public async Task GetOwnerIdAsync_WhenUserIsSoftDeletedOrUnknown_ReturnsNull()
    {
        await SeedUserAsync("uid-deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new CartRepositoryImpl(context);

        Assert.Null(await repository.GetOwnerIdAsync("uid-deleted"));
        Assert.Null(await repository.GetOwnerIdAsync("uid-unknown"));
    }

    [Fact]
    public async Task GetActiveByOwnerAsync_WhenCartIsActive_ReturnsCartWithItemsAndProducts()
    {
        var user = await SeedUserAsync("uid-active");
        var seeded = await SeedCartAsync(user.Id);
        await using var context = CreateContext();

        var result = await new CartRepositoryImpl(context).GetActiveByOwnerAsync("uid-active");

        Assert.NotNull(result);
        Assert.Equal(seeded.Id, result.Id);
        Assert.Equal("uid-active", result.Owner.FirebaseUid);
        Assert.Null(result.Order);
        Assert.NotNull(Assert.Single(result.Items).Product);
    }

    [Fact]
    public async Task GetActiveByOwnerAsync_WithSeveralActiveCarts_ReturnsTheMostRecent()
    {
        var user = await SeedUserAsync("uid-recent");
        await SeedCartAsync(user.Id);
        await Task.Delay(20);
        var newest = await SeedCartAsync(user.Id);
        await using var context = CreateContext();

        var result = await new CartRepositoryImpl(context).GetActiveByOwnerAsync("uid-recent");

        Assert.NotNull(result);
        Assert.Equal(newest.Id, result.Id);
    }

    [Theory]
    [InlineData("deleted")]
    [InlineData("checkedOut")]
    [InlineData("withOrder")]
    public async Task GetActiveByOwnerAsync_WhenCartIsNotActive_ReturnsNull(string state)
    {
        var user = await SeedUserAsync("uid-inactive");
        await SeedCartAsync(user.Id, cart =>
        {
            switch (state)
            {
                case "deleted": cart.Deleted = true; break;
                case "checkedOut": cart.IsCheckedOut = true; break;
                case "withOrder": cart.Order = new QatuOrder { CartId = cart.Id, Total = 1m }; break;
            }
        });
        await using var context = CreateContext();

        Assert.Null(await new CartRepositoryImpl(context).GetActiveByOwnerAsync("uid-inactive"));
    }

    [Fact]
    public async Task GetActiveByOwnerAsync_WhenOwnerIsSoftDeletedOrDifferent_ReturnsNull()
    {
        var deletedOwner = await SeedUserAsync("uid-deleted-owner", deleted: true);
        await SeedCartAsync(deletedOwner.Id);
        var activeOwner = await SeedUserAsync("uid-other-owner");
        await SeedCartAsync(activeOwner.Id);
        await using var context = CreateContext();
        var repository = new CartRepositoryImpl(context);

        Assert.Null(await repository.GetActiveByOwnerAsync("uid-deleted-owner"));
        Assert.Null(await repository.GetActiveByOwnerAsync("uid-nobody"));
    }

    [Fact]
    public async Task GetProductAsync_WhenProductIsActive_ReturnsProduct()
    {
        var product = await SeedProductAsync();
        await using var context = CreateContext();

        var result = await new CartRepositoryImpl(context).GetProductAsync(product.Id);

        Assert.NotNull(result);
        Assert.Equal(product.ProductCode, result.ProductCode);
    }

    [Fact]
    public async Task GetProductAsync_WhenProductIsSoftDeletedOrUnknown_ReturnsNull()
    {
        var deleted = await SeedProductAsync(deleted: true);
        await using var context = CreateContext();
        var repository = new CartRepositoryImpl(context);

        Assert.Null(await repository.GetProductAsync(deleted.Id));
        Assert.Null(await repository.GetProductAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AddAsync_OnlyPersistsTheCartAfterSaveChangesAsync()
    {
        var user = await SeedUserAsync("uid-add");
        var cart = new Cart { Id = Guid.NewGuid(), OwnerId = user.Id };
        await using (var context = CreateContext())
        {
            var repository = new CartRepositoryImpl(context);

            await repository.AddAsync(cart);

            await using (var before = CreateContext())
                Assert.Equal(0, await before.Carts.CountAsync());

            await repository.SaveChangesAsync();
        }

        await using var verify = CreateContext();
        var stored = await verify.Carts.SingleAsync();
        Assert.Equal(cart.Id, stored.Id);
        Assert.NotEqual(default, stored.CreatedOn);
        Assert.False(stored.IsCheckedOut);
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsChangesMadeToLoadedCartItems()
    {
        var user = await SeedUserAsync("uid-save");
        var seeded = await SeedCartAsync(user.Id);
        await using (var context = CreateContext())
        {
            var repository = new CartRepositoryImpl(context);
            var cart = await repository.GetByOwnerAsync(seeded.Id, "uid-save");
            cart!.Items.Single().Quantity = 4;

            await repository.SaveChangesAsync();
        }

        await using var verify = CreateContext();
        Assert.Equal(4, (await verify.CartItems.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenActiveCartIndexIsViolated_ThrowsInvalidStateException()
    {
        var user = await SeedUserAsync("uid-conflict");
        var failure = new DbUpdateException("conflict", new PostgresException(
            "duplicate key value", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation,
            constraintName: ActiveCartIndex));
        await using var context = CreateContext(new FailingSave(failure));
        var repository = new CartRepositoryImpl(context);
        await repository.AddAsync(new Cart { Id = Guid.NewGuid(), OwnerId = user.Id });

        var exception = await Assert.ThrowsAsync<InvalidStateException>(() => repository.SaveChangesAsync());

        Assert.Contains("active cart already exists", exception.Message);
    }

    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation, "IX_Other_Index")]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation, ActiveCartIndex)]
    public async Task SaveChangesAsync_WhenPostgresErrorIsNotTheActiveCartConflict_PropagatesDbUpdateException(
        string sqlState, string constraint)
    {
        var user = await SeedUserAsync("uid-other-error");
        var failure = new DbUpdateException("other", new PostgresException(
            "database error", "ERROR", "ERROR", sqlState, constraintName: constraint));
        await using var context = CreateContext(new FailingSave(failure));
        var repository = new CartRepositoryImpl(context);
        await repository.AddAsync(new Cart { Id = Guid.NewGuid(), OwnerId = user.Id });

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());

        Assert.Same(failure, exception);
    }

    [Fact]
    public async Task SaveChangesAsync_WhenInnerExceptionIsNotPostgres_PropagatesDbUpdateException()
    {
        var user = await SeedUserAsync("uid-not-postgres");
        var failure = new DbUpdateException("other", new InvalidOperationException("boom"));
        await using var context = CreateContext(new FailingSave(failure));
        var repository = new CartRepositoryImpl(context);
        await repository.AddAsync(new Cart { Id = Guid.NewGuid(), OwnerId = user.Id });

        await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync());
    }

    [Fact]
    public async Task RemoveItem_DeletesTheItemOnSaveButKeepsTheProduct()
    {
        var user = await SeedUserAsync("uid-remove");
        var seeded = await SeedCartAsync(user.Id);
        await using (var context = CreateContext())
        {
            var repository = new CartRepositoryImpl(context);
            var cart = await repository.GetByOwnerAsync(seeded.Id, "uid-remove");

            repository.RemoveItem(cart!.Items.Single());
            await repository.SaveChangesAsync();
        }

        await using var verify = CreateContext();
        Assert.Equal(0, await verify.CartItems.CountAsync());
        Assert.Equal(1, await verify.Products.CountAsync());
        Assert.Equal(1, await verify.Carts.CountAsync());
    }

    private async Task<QatuUser> SeedUserAsync(string firebaseUid, bool deleted = false)
    {
        await using var context = CreateContext();
        var user = new QatuUser
        {
            Id = Guid.NewGuid(),
            FirebaseUid = firebaseUid,
            Username = $"user-{firebaseUid}",
            Name = "Test User",
            Email = $"{firebaseUid}@test.com",
            Deleted = deleted
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private async Task<Cart> SeedCartAsync(Guid ownerId, Action<Cart>? customize = null)
    {
        await using var context = CreateContext();
        var cart = new Cart { Id = Guid.NewGuid(), OwnerId = ownerId };
        cart.Items.Add(NewItem(cart));
        customize?.Invoke(cart);
        context.Carts.Add(cart);
        await context.SaveChangesAsync();
        return cart;
    }

    private async Task<Product> SeedProductAsync(bool deleted = false)
    {
        await using var context = CreateContext();
        var product = NewProduct();
        product.Deleted = deleted;
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product;
    }

    private static CartItem NewItem(Cart cart)
    {
        var product = NewProduct();
        return new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = cart.Id,
            Cart = cart,
            ProductId = product.Id,
            Product = product,
            Quantity = 1
        };
    }

    private static Product NewProduct() => new()
    {
        Id = Guid.NewGuid(),
        ProductCode = Guid.NewGuid().ToString(),
        ProductName = "Test product",
        CostPrice = 10m,
        MarkupPercentage = 25m,
        InStock = 10,
        Description = "description test"
    };

    private sealed class FailingSave(Exception exception) : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            throw exception;
        }
    }
}