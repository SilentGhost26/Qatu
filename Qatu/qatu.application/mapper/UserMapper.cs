using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;
/// <summary>
/// Represents the utility to map the user entity between different Dtos
/// </summary>
public class UserMapper
{
    public UserResponseDto ToResponseDto(QatuUser user)
    {
        return new UserResponseDto
        {
            FirebaseUid = user.FirebaseUid,
            Username = user.Username,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role
        };
    }

    public QatuUser ToEntity(UserRegisterDto dto, string uid, string email)
    {
        return new QatuUser
        {
            FirebaseUid = uid,
            Username = dto.Username,
            Name = dto.Name,
            Email = email,
        };
    }
}