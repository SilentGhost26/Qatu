using System.ComponentModel.DataAnnotations;
using Qatu.Domain.Enums;

namespace qatu.application.dto;

public class CreateRequestDto
{
    [Required(ErrorMessage = "SellerType is mandatory")]
    public required SellerType? SellerType { get; set; }
    
    [Required(ErrorMessage = "Address is mandatory")]
    public required string Address { get; set; }
    
    public string? CompanyName { get; set; } = null;
    public string? BusinessField { get; set; } = null;
}