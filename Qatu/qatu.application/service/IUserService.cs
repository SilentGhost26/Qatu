using qatu.application.dto;

namespace qatu.application.service;

public interface IUserService
{
    Task<UserResponseDto> RegisterAsync(UserRegisterDto dto, string uid, string email, CancellationToken cancellationToken = default);
}