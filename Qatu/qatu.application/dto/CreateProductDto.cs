using System.ComponentModel.DataAnnotations;
using Qatu.Domain.Enums;

namespace qatu.application.dto;

public class CreateProductDto
{
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; } = ProductCategory.General;
    public required ImageDto MainImage { get; set; }
    [Range(0, double.MaxValue, ErrorMessage = "CostPrice must be greater than zero")]
    public decimal CostPrice { get; set; }
    [Range(0, double.MaxValue, ErrorMessage = "MarkupPercentage must be greater than zero")]
    public decimal MarkupPercentage { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Stock must be greater than zero")]
    public int Stock { get; set; }
    public required string Description { get; set; }
    public ICollection<ImageDto> DetailImages { get; set; } = new List<ImageDto>();
}