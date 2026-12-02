using Qatu.Domain.Enums;

namespace qatu.application.dto;

/// <summary>Contains product information displayed in the customer catalog.</summary>
public class ProductCustomerResponseDto
{
    public Guid Id { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public decimal Price { get; set; }
    public required string ProductCode { get; set; }
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; }
    public string? ImageUrl { get; set; }
    public decimal CostPrice { get; set; }
    public int InStock { get; set; }
    public required string Description { get; set; } 
    public decimal SalePrice { get; set; }
    public required Guid SalespersonId { get; set; }
}
