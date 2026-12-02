using System.ComponentModel.DataAnnotations;
using Qatu.Domain.Enums;

namespace qatu.application.dto;
/// <summary>
/// Represents the necessary information to register a user
/// </summary>
public class UserRegisterDto
{
    [Required(ErrorMessage = "Username is mandatory")]
    public required string Username { get; set; }
    
    [Required(ErrorMessage = "Name is mandatory")]
    public required string Name { get; set; }
}