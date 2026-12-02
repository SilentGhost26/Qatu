using Qatu.Domain.Enums;

namespace qatu.application.dto;

public class ProductResponseDto
{
    public Guid Id { get; set; }
    public required string ProductCode { get; set; }
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; }
    public string? ImageUrl { get; set; }
    public decimal CostPrice { get; set; }
    public int InStock { get; set; }
    public required string Description { get; set; }
    public decimal MarkupPercentage { get; set; }
    public decimal ProfitMarginPercentage { get; set; }
    public ICollection<ImageResponseDto> DetailImages { get; set; } = new List<ImageResponseDto>();
    public required Guid SalespersonId { get; set; }
}