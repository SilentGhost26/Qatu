using qatu.application.mapper;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.application.mapper;

public class OrderMapperTests
{
    private readonly OrderMapper _mapper = new();

    [Fact]
    public void ToResponseDto_MapsOrderFieldsAndItems()
    {
        var createdOn = new DateTimeOffset(2026, 11, 5, 10, 0, 0, TimeSpan.Zero);
        var item = new OrderItem { Id = Guid.NewGuid(), ProductId = Guid.NewGuid(), Quantity = 3, UnitPrice = 12.50m };
        var order = new QatuOrder
        {
            Id = Guid.NewGuid(),
            Total = 37.50m,
            CreatedOn = createdOn,
            Status = OrderStatus.Pending,
            Items = new List<OrderItem> { item }
        };

        var result = _mapper.ToResponseDto(order);

        Assert.Equal(order.Id, result.Id);
        Assert.Equal(37.50m, result.Total);
        Assert.Equal(createdOn, result.CreatedOn);
        Assert.Equal(OrderStatus.Pending, result.Status);
        var mapped = Assert.Single(result.Items);
        Assert.Equal(item.Id, mapped.Id);
        Assert.Equal(item.ProductId, mapped.ProductId);
        Assert.Equal(3, mapped.Quantity);
        Assert.Equal(12.50m, mapped.UnitPrice);
        Assert.Equal(37.50m, mapped.Subtotal);
    }

    [Fact]
    public void ToResponseDto_UsesHistoricalUnitPriceForEachItemSubtotal()
    {
        var order = new QatuOrder
        {
            Items = new List<OrderItem>
            {
                new() { Quantity = 2, UnitPrice = 5m },
                new() { Quantity = 4, UnitPrice = 2.25m }
            }
        };

        var result = _mapper.ToResponseDto(order);

        Assert.Equal(new[] { 10m, 9m }, result.Items.Select(i => i.Subtotal));
    }

    [Fact]
    public void ToResponseDto_WhenOrderHasNoItems_ReturnsEmptyItems()
    {
        Assert.Empty(_mapper.ToResponseDto(new QatuOrder()).Items);
    }

    [Theory]
    [InlineData(OrderStatus.Pending)]
    public void ToResponseDto_PreservesStatus(OrderStatus status)
    {
        Assert.Equal(status, _mapper.ToResponseDto(new QatuOrder { Status = status }).Status);
    }
}