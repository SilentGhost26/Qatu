using Qatu.Domain.Enums;

namespace Qatu.Domain.Entities;

/// <summary>
/// Represents a user linked to a Firebase identity, with a single role and owned carts.
/// </summary>
public class QatuUser : AuditableEntity
{
    public required string FirebaseUid { get; set; }
    public required string Username { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public UserRole Role { get; set; } = UserRole.Customer;
    public ICollection<Cart> Carts { get; set; } = new List<Cart>();
    public ICollection<QatuRequest> Requests { get; set; } = new List<QatuRequest>();
}
