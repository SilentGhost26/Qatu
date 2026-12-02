using qatu.application.dto;
using qatu.application.mapper;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.application.mapper;

public class UserMapperTests
{
    private readonly UserMapper _mapper = new();

    [Fact]
    public void ToResponseDto_MapsUserFields()
    {
        var role = Enum.GetValues<UserRole>().First(r => r != UserRole.Customer);
        var user = new QatuUser
        {
            FirebaseUid = "uid-1",
            Username = "test-user",
            Name = "Test User",
            Email = "test-user@test.com",
            Role = role
        };

        var result = _mapper.ToResponseDto(user);

        Assert.Equal("uid-1", result.FirebaseUid);
        Assert.Equal("test-user", result.Username);
        Assert.Equal("Test User", result.Name);
        Assert.Equal("test-user@test.com", result.Email);
        Assert.Equal(role, result.Role);
    }

    [Fact]
    public void ToEntity_UsesUidAndEmailFromParametersAndDefaultsToCustomer()
    {
        var dto = new UserRegisterDto { Username = "test-user", Name = "Test User" };

        var result = _mapper.ToEntity(dto, "uid-2", "token@test.com");

        Assert.Equal("uid-2", result.FirebaseUid);
        Assert.Equal("test-user", result.Username);
        Assert.Equal("Test User", result.Name);
        Assert.Equal("token@test.com", result.Email);
        Assert.Equal(UserRole.Customer, result.Role);
    }
}