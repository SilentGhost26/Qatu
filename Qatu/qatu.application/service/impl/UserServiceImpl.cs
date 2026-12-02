using System.Net.Mail;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using Qatu.Domain.Entities;
using qatu.domain.repository;

namespace qatu.application.service.impl;

/// <summary>
/// Registers Qatu users and synchronizes their persisted role with Firebase.
/// </summary>
/// <param name="userRepository">The user persistence service.</param>
/// <param name="roleService">The Firebase role service.</param>
/// <param name="userMapper">The user mapper.</param>
public class UserServiceImpl(IUserRepository userRepository, IRoleService roleService, UserMapper userMapper) : IUserService
{
    /// <summary>
    /// Creates a user or resumes registration without changing an existing profile.
    /// </summary>
    /// <param name="dto">The required profile information.</param>
    /// <param name="uid">The Firebase UID from the authenticated token.</param>
    /// <param name="email">The email from the authenticated token.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The persisted user after its role is synchronized with Firebase.</returns>
    /// <exception cref="InvalidStructureException">The required profile information is invalid.</exception>
    public async Task<UserResponseDto> RegisterAsync(UserRegisterDto dto, string uid, string email, CancellationToken cancellationToken = default)
    {
        var user = userMapper.ToEntity(dto, uid, email);
        ValidateStructure(user);
        
        var registeredUser = await userRepository.GetByFirebaseUid(uid, cancellationToken)
                             ?? await userRepository.SaveAsync(user, cancellationToken);

        await roleService.AddNewRoleAsync(uid, registeredUser.Role, cancellationToken);

        return userMapper.ToResponseDto(registeredUser);
    }

    private void ValidateStructure(QatuUser userRegister)
    {
        if (string.IsNullOrWhiteSpace(userRegister.FirebaseUid)) throw new InvalidStructureException("FirebaseUid is mandatory");
        if (string.IsNullOrWhiteSpace(userRegister.Username)) throw new InvalidStructureException("Username is mandatory");
        if (string.IsNullOrWhiteSpace(userRegister.Name)) throw new InvalidStructureException("Name is mandatory");
        if (string.IsNullOrWhiteSpace(userRegister.Email)) throw new InvalidStructureException("Email is mandatory");
        try
        {
            var addr = new MailAddress(userRegister.Email);
            if (addr.Address != userRegister.Email) throw new InvalidStructureException("Invalid email");
        }
        catch (Exception)
        {
            throw new InvalidStructureException("Invalid email");
        }
    }
}
