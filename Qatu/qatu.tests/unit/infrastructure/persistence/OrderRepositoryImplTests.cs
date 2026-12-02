using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class OrderRepositoryImplTests
{
    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options);

    [Fact]
    public async Task GenerateAsync_WithAvailableStock_ReturnsPendingOrderWithTotalAndHistoricalPrices()
    {
        var seeded = await SeedCartAsync((10m, 25m, 1, 10), (20m, 10m, 2, 10));
        await using var context = CreateContext();
        var cart = await LoadCartAsync(context, seeded.Id);

        var order = await new OrderRepositoryImpl(context).GenerateAsync(cart);

        Assert.Equal(seeded.Id, order.CartId);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(56.50m, order.Total);
        Assert.Equal(2, order.Items.Count);
        var first = order.Items.Single(item => item.ProductId == seeded.Items.First().ProductId);
        Assert.Equal(1, first.Quantity);
        Assert.Equal(12.50m, first.UnitPrice);
        var second = order.Items.Single(item => item.ProductId == seeded.Items.Last().ProductId);
        Assert.Equal(2, second.Quantity);
        Assert.Equal(22.00m, second.UnitPrice);
    }

    [Fact]
    public async Task GenerateAsync_WithAvailableStock_PersistsOrderChecksOutCartAndDecrementsStock()
    {
        var seeded = await SeedCartAsync((10m, 25m, 1, 10), (20m, 10m, 2, 10));
        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id);
            await new OrderRepositoryImpl(context).GenerateAsync(cart);
        }

        await using var verify = CreateContext();
        var order = await verify.Orders.Include(value => value.Items).SingleAsync();
        Assert.Equal(seeded.Id, order.CartId);
        Assert.Equal(56.50m, order.Total);
        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal(2, order.Items.Count);
        Assert.NotEqual(default, order.CreatedOn);
        Assert.Equal(0, await verify.CartItems.CountAsync());
        Assert.True((await verify.Carts.SingleAsync()).IsCheckedOut);
        Assert.Equal(9, (await verify.Products.SingleAsync(p => p.Id == seeded.Items.First().ProductId)).InStock);
        Assert.Equal(8, (await verify.Products.SingleAsync(p => p.Id == seeded.Items.Last().ProductId)).InStock);
    }

    [Fact]
    public async Task GenerateAsync_WhenItemProductIsNotLoaded_LoadsItFromTheDatabase()
    {
        var seeded = await SeedCartAsync((10m, 25m, 3, 10));
        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id, withProducts: false);
            Assert.Null(cart.Items.Single().Product);

            var order = await new OrderRepositoryImpl(context).GenerateAsync(cart);

            Assert.Equal(37.50m, order.Total);
            Assert.Equal(12.50m, Assert.Single(order.Items).UnitPrice);
        }

        await using var verify = CreateContext();
        Assert.Equal(7, (await verify.Products.SingleAsync()).InStock);
    }

    [Fact]
    public async Task GenerateAsync_WhenQuantityEqualsStock_AllowsOrderAndLeavesNoStock()
    {
        var seeded = await SeedCartAsync((10m, 25m, 5, 5));
        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id);

            var order = await new OrderRepositoryImpl(context).GenerateAsync(cart);

            Assert.Equal(62.50m, order.Total);
        }

        await using var verify = CreateContext();
        Assert.Equal(0, (await verify.Products.SingleAsync()).InStock);
    }

    [Fact]
    public async Task GenerateAsync_WhenQuantityExceedsStock_ThrowsAndPersistsNothing()
    {
        var seeded = await SeedCartAsync((10m, 25m, 6, 5));
        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new OrderRepositoryImpl(context).GenerateAsync(cart));

            Assert.Contains("exceed available stock", exception.Message);
        }

        await AssertNothingPersistedAsync(seeded);
    }

    [Fact]
    public async Task GenerateAsync_WhenALaterItemExceedsStock_DoesNotPersistEarlierStockChanges()
    {
        var seeded = await SeedCartAsync((10m, 25m, 2, 10), (20m, 10m, 9, 3));
        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new OrderRepositoryImpl(context).GenerateAsync(cart));
        }

        await AssertNothingPersistedAsync(seeded);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GenerateAsync_WhenProductIsSoftDeleted_ThrowsAndPersistsNothing(bool productLoaded)
    {
        var seeded = await SeedCartAsync((10m, 25m, 1, 10));
        await using (var context = CreateContext())
        {
            var product = await context.Products.SingleAsync();
            product.Deleted = true;
            await context.SaveChangesAsync();
        }

        await using (var context = CreateContext())
        {
            var cart = await LoadCartAsync(context, seeded.Id, productLoaded);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                new OrderRepositoryImpl(context).GenerateAsync(cart));

            Assert.Contains("no longer available", exception.Message);
        }

        await AssertNothingPersistedAsync(seeded);
    }

    [Fact]
    public async Task SaveChangesAsync_PersistsPendingChangesAndSetsEditedOn()
    {
        var seeded = await SeedCartAsync((10m, 25m, 1, 10));
        await using (var context = CreateContext())
        {
            var product = await context.Products.SingleAsync();
            product.InStock = 3;

            await new OrderRepositoryImpl(context).SaveChangesAsync();
        }

        await using var verify = CreateContext();
        var stored = await verify.Products.SingleAsync(p => p.Id == seeded.Items.Single().ProductId);
        Assert.Equal(3, stored.InStock);
        Assert.NotNull(stored.EditedOn);
    }

    private async Task AssertNothingPersistedAsync(Cart seeded)
    {
        await using var context = CreateContext();
        Assert.Equal(0, await context.Orders.CountAsync());
        Assert.Equal(0, await context.OrderItems.CountAsync());
        Assert.False((await context.Carts.SingleAsync(c => c.Id == seeded.Id)).IsCheckedOut);
        Assert.Equal(seeded.Items.Count, await context.CartItems.CountAsync());
        foreach (var item in seeded.Items)
        {
            var product = await context.Products.SingleAsync(p => p.Id == item.ProductId);
            Assert.Equal(item.Product.InStock, product.InStock);
        }
    }

    private static Task<Cart> LoadCartAsync(QatuDbContext context, Guid cartId, bool withProducts = true)
    {
        IQueryable<Cart> query = withProducts
            ? context.Carts.Include(cart => cart.Items).ThenInclude(item => item.Product)
            : context.Carts.Include(cart => cart.Items);
        return query.SingleAsync(cart => cart.Id == cartId);
    }

    private async Task<Cart> SeedCartAsync(params (decimal Cost, decimal Markup, int Quantity, int Stock)[] lines)
    {
        await using var context = CreateContext();
        var user = new QatuUser
        {
            Id = Guid.NewGuid(),
            FirebaseUid = $"uid-{Guid.NewGuid()}",
            Username = $"user-{Guid.NewGuid():N}",
            Name = "Test User",
            Email = $"{Guid.NewGuid():N}@test.com"
        };
        var cart = new Cart { Id = Guid.NewGuid(), OwnerId = user.Id, Owner = user };
        foreach (var line in lines)
            cart.Items.Add(NewItem(cart, line.Cost, line.Markup, line.Quantity, line.Stock));
        context.Carts.Add(cart);
        await context.SaveChangesAsync();
        return cart;
    }

    private static CartItem NewItem(Cart cart, decimal cost, decimal markup, int quantity, int stock)
    {
        var product = new Product
        {
            Id = Guid.NewGuid(),
            ProductCode = Guid.NewGuid().ToString(),
            ProductName = "Test product",
            CostPrice = cost,
            MarkupPercentage = markup,
            InStock = stock,
            Description = "description test"
        };
        return new CartItem
        {
            Id = Guid.NewGuid(),
            CartId = cart.Id,
            Cart = cart,
            ProductId = product.Id,
            Product = product,
            Quantity = quantity
        };
    }
}