using Qatu.Domain.Enums;

namespace qatu.application.dto;

public class RequestResponseDto
{
    public string Id { get; set; } = null!;
    public string UserId { get; set; } = null!;
    public SellerType SellerType { get; set; }
    public required string Address { get; set; }
    public string? CompanyName { get; set; } = null;
    public string? BusinessField { get; set; } = null;
    public RequestStatus Status { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
}