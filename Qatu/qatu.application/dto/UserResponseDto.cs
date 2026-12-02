using Qatu.Domain.Enums;

namespace qatu.application.dto;
/// <summary>
/// Represents the information that can be sent as a response for user information
/// </summary>
public class UserResponseDto
{
    public required string FirebaseUid { get; set; }
    public required string Username { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public UserRole Role { get; set; }
}