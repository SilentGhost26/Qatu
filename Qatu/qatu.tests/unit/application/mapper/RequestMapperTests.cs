using qatu.application.dto;
using qatu.application.mapper;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.application.mapper;

public class RequestMapperTests
{
    private readonly RequestMapper _mapper = new();

    [Fact]
    public void ToResponseDto_MapsFieldsAndConvertsIdsToStrings()
    {
        var request = new QatuRequest
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            SellerType = Enum.GetValues<SellerType>().First(),
            Address = "Av. Siempre Viva 123",
            CompanyName = "Acme",
            BusinessField = "Retail",
            Status = RequestStatus.Pending,
            CreatedOn = DateTimeOffset.UtcNow
        };

        var result = _mapper.ToResponseDto(request);

        Assert.Equal(request.Id.ToString(), result.Id);
        Assert.Equal(request.UserId.ToString(), result.UserId);
        Assert.Equal(request.SellerType, result.SellerType);
        Assert.Equal("Av. Siempre Viva 123", result.Address);
        Assert.Equal("Acme", result.CompanyName);
        Assert.Equal("Retail", result.BusinessField);
        Assert.Equal(RequestStatus.Pending, result.Status);
        Assert.Equal(request.CreatedOn, result.CreatedOn);
    }

    [Fact]
    public void ToResponseDto_WithoutCompanyData_KeepsThemNull()
    {
        var result = _mapper.ToResponseDto(new QatuRequest { Address = "addr" });

        Assert.Null(result.CompanyName);
        Assert.Null(result.BusinessField);
    }

    [Fact]
    public void ToEntity_MapsDtoAndUserIdWithPendingStatus()
    {
        var userId = Guid.NewGuid();
        var sellerType = Enum.GetValues<SellerType>().Last();
        var dto = new CreateRequestDto
        {
            SellerType = sellerType,
            Address = "addr",
            CompanyName = "Acme",
            BusinessField = "Retail"
        };

        var result = _mapper.ToEntity(dto, userId);

        Assert.Equal(userId, result.UserId);
        Assert.Equal(sellerType, result.SellerType);
        Assert.Equal("addr", result.Address);
        Assert.Equal("Acme", result.CompanyName);
        Assert.Equal("Retail", result.BusinessField);
        Assert.Equal(RequestStatus.Pending, result.Status);
    }

    [Fact]
    public void ToEntity_WhenSellerTypeIsNull_ThrowsInvalidOperationException()
    {
        var dto = new CreateRequestDto { SellerType = null, Address = "addr" };

        Assert.Throws<InvalidOperationException>(() => _mapper.ToEntity(dto, Guid.NewGuid()));
    }
}