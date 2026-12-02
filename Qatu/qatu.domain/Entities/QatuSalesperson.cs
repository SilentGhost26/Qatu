using Qatu.Domain.Enums;

namespace Qatu.Domain.Entities;

public class QatuSalesperson : AuditableEntity
{
    public Guid UserId { get; set; }
    public QatuUser User { get; set; } = null!;
    public SellerType SellerType { get; set; }
    public required string Address { get; set; }
    public string? CompanyName { get; set; } = null;
    public string? BusinessField { get; set; } = null;
    public ICollection<Product> Products { get; set; } = new List<Product>();
}