namespace Qatu.Domain.Entities;

/// <summary>
/// Provides an identifier, audit timestamps, and a soft deletion flag for domain entities.
/// </summary>
public abstract class AuditableEntity
{
    public Guid Id { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset? EditedOn { get; set; }
    public bool Deleted { get; set; }
}
