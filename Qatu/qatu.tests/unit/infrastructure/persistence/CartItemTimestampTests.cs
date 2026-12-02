using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Qatu.Domain.Entities;
using Qatu.Infrastructure.Persistence;

namespace qatu.tests.unit.infrastructure.persistence;

public class CartItemTimestampTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaveChanges_ForNewItem_AssignsUtcCreationTime(bool asynchronous)
    {
        var capture = new SaveCapture();
        using var context = CreateContext(capture);
        var item = new CartItem { CartId = Guid.NewGuid(), ProductId = Guid.NewGuid(), Quantity = 1 };
        context.CartItems.Add(item);
        var before = DateTimeOffset.UtcNow;

        if (asynchronous) await context.SaveChangesAsync();
        else context.SaveChanges();

        Assert.InRange(capture.CreatedOn, before, DateTimeOffset.UtcNow);
        Assert.Equal(TimeSpan.Zero, capture.CreatedOn.Offset);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SaveChanges_ForExistingItem_PreservesOriginalCreationTime(bool asynchronous)
    {
        var capture = new SaveCapture();
        using var context = CreateContext(capture);
        var original = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var item = new CartItem
        {
            Id = Guid.NewGuid(), CartId = Guid.NewGuid(), ProductId = Guid.NewGuid(),
            Quantity = 1, CreatedOn = original
        };
        context.CartItems.Attach(item);
        item.Quantity = 2;
        item.CreatedOn = original.AddDays(1);

        if (asynchronous) await context.SaveChangesAsync();
        else context.SaveChanges();

        Assert.Equal(original, capture.CreatedOn);
        Assert.False(capture.CreationTimeModified);
    }

    private static QatuDbContext CreateContext(SaveCapture capture)
    {
        return new QatuDbContext(new DbContextOptionsBuilder<QatuDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .AddInterceptors(capture)
            .Options);
    }

    private sealed class SaveCapture : SaveChangesInterceptor
    {
        public DateTimeOffset CreatedOn { get; private set; }
        public bool CreationTimeModified { get; private set; }

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData, InterceptionResult<int> result)
        {
            return Capture(eventData);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(Capture(eventData));
        }

        private InterceptionResult<int> Capture(DbContextEventData eventData)
        {
            var entry = eventData.Context!.ChangeTracker.Entries<CartItem>().Single();
            CreatedOn = entry.Entity.CreatedOn;
            CreationTimeModified = entry.Property(item => item.CreatedOn).IsModified;
            return InterceptionResult<int>.SuppressWithResult(1);
        }
    }
}
