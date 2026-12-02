using System.ComponentModel.DataAnnotations;
using Qatu.Domain.Enums;

namespace qatu.application.dto;

/// <summary>
/// This Dto defines the structure of a request to update a product
/// This just allow to modify the text and numerical fields
/// This doesn't modify the images
/// </summary>
public class UpdateProductDto
{
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; } = ProductCategory.General;
    [Range(0, double.MaxValue, ErrorMessage = "CostPrice must be greater than zero")]
    public decimal CostPrice { get; set; }
    [Range(0, double.MaxValue, ErrorMessage = "MarkupPercentage must be greater than zero")]
    public decimal MarkupPercentage { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Stock must be greater than zero")]
    public int Stock { get; set; }
    public required string Description { get; set; }
}
