using qatu.application.mapper;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.application.mapper;

public class SalespersonMapperTests
{
    private readonly SalespersonMapper _mapper = new();

    [Fact]
    public void ToResponseDto_WithAllFields_MapsEveryProperty()
    {
        var salesperson = new QatuSalesperson
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            User = CreateUser("seller-user"),
            SellerType = SellerType.Company,
            Address = "Av. Test 123",
            CompanyName = "Acme",
            BusinessField = "Electronics"
        };

        var result = _mapper.ToResponseDto(salesperson);

        Assert.Equal(salesperson.Id.ToString(), result.Id);
        Assert.Equal(salesperson.UserId.ToString(), result.UserId);
        Assert.Equal("seller-user", result.Username);
        Assert.Equal(SellerType.Company, result.SellerType);
        Assert.Equal("Av. Test 123", result.Address);
        Assert.Equal("Acme", result.CompanyName);
        Assert.Equal("Electronics", result.BusinessField);
    }

    [Fact]
    public void ToResponseDto_WhenUserIsNotLoaded_ReturnsNullUsername()
    {
        var salesperson = new QatuSalesperson
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            User = null!,
            Address = "Calle 1"
        };

        var result = _mapper.ToResponseDto(salesperson);

        Assert.Null(result.Username);
        Assert.Equal(salesperson.UserId.ToString(), result.UserId);
    }

    [Fact]
    public void ToResponseDto_ForIndividualSeller_KeepsCompanyFieldsNull()
    {
        var salesperson = new QatuSalesperson
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            User = CreateUser("individual"),
            SellerType = SellerType.Individual,
            Address = "Calle 1"
        };

        var result = _mapper.ToResponseDto(salesperson);

        Assert.Equal(SellerType.Individual, result.SellerType);
        Assert.Null(result.CompanyName);
        Assert.Null(result.BusinessField);
    }

    [Theory]
    [InlineData(SellerType.Individual)]
    [InlineData(SellerType.Company)]
    public void FromRequestToEntity_CopiesRequestData(SellerType sellerType)
    {
        var request = new QatuRequest
        {
            UserId = Guid.NewGuid(),
            SellerType = sellerType,
            Address = "Calle Request 5",
            CompanyName = "Request Co",
            BusinessField = "Retail"
        };

        var result = _mapper.FromRequestToEntity(request);

        Assert.Equal(request.UserId, result.UserId);
        Assert.Equal(sellerType, result.SellerType);
        Assert.Equal("Calle Request 5", result.Address);
        Assert.Equal("Request Co", result.CompanyName);
        Assert.Equal("Retail", result.BusinessField);
    }

    [Fact]
    public void FromRequestToEntity_WithoutOptionalFields_LeavesThemNull()
    {
        var request = new QatuRequest { UserId = Guid.NewGuid(), Address = "Calle 1" };

        var result = _mapper.FromRequestToEntity(request);

        Assert.Null(result.CompanyName);
        Assert.Null(result.BusinessField);
    }

    [Fact]
    public void FromRequestToEntity_DoesNotCopyRequestIdentityNorAuditState()
    {
        var request = new QatuRequest
        {
            Id = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Address = "Calle 1",
            Deleted = true,
            CreatedOn = DateTimeOffset.UtcNow.AddDays(-3)
        };

        var result = _mapper.FromRequestToEntity(request);

        Assert.Equal(Guid.Empty, result.Id);
        Assert.False(result.Deleted);
        Assert.Equal(default, result.CreatedOn);
        Assert.Null(result.EditedOn);
        Assert.Null(result.User);
        Assert.Empty(result.Products);
    }

    private static QatuUser CreateUser(string username) => new()
    {
        FirebaseUid = $"uid-{username}",
        Username = username,
        Name = "Test User",
        Email = $"{username}@test.com"
    };
}