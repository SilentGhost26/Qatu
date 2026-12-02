using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;

/// <summary>Maps products to customer-facing catalog responses.</summary>
public class ProductMapper(ImageMapper imageMapper)
{
    /// <summary>Projects product data into a catalog query that can be translated to SQL.</summary>
    /// <param name="products">The source product query.</param>
    /// <returns>The deferred customer catalog projection.</returns>
    public IQueryable<ProductCustomerResponseDto> ProjectToCustomerResponse(IQueryable<Product> products)
    {
        return products.Select(product => new ProductCustomerResponseDto
        {
            Id = product.Id,
            Price = decimal.Round(product.CostPrice * (1m + product.MarkupPercentage / 100m), 2),
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            Category = product.Category,
            ImageUrl = product.ImageUrl,
            CostPrice = product.CostPrice,
            InStock = product.InStock,
            Description = product.Description,
            SalePrice = decimal.Round(product.CostPrice * (1m + product.MarkupPercentage / 100m), 2),
            CreatedOn = product.CreatedOn,
            SalespersonId = product.SalespersonId,
        });
    }

    /// <summary>Maps a product and its calculated sale price to a catalog response.</summary>
    /// <param name="product">The product to map.</param>
    /// <returns>The customer-facing product data.</returns>
    public ProductCustomerResponseDto ToCustomerResponseDto(Product product)
    {
        return new ProductCustomerResponseDto
        {
            Id = product.Id,
            CreatedOn = product.CreatedOn,
            Price = product.CalculateSalePrice(),
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            Category = product.Category,
            ImageUrl = product.ImageUrl,
            CostPrice = product.CostPrice,
            InStock = product.InStock,
            Description = product.Description,
            SalePrice = product.CalculateSalePrice(),
            SalespersonId = product.SalespersonId,
        };
    }
    
    public ProductResponseDto ToResponseDto(Product product)
    {
        return new ProductResponseDto
        {
            Id = product.Id,
            ProductCode = product.ProductCode,
            ProductName = product.ProductName,
            Category = product.Category,
            ImageUrl = product.ImageUrl,
            CostPrice = product.CostPrice,
            InStock = product.InStock,
            Description = product.Description,
            MarkupPercentage = product.MarkupPercentage,
            ProfitMarginPercentage = product.ProfitMarginPercentage,
            SalespersonId = product.SalespersonId,
            DetailImages = product.DetailImages?.Select(imageMapper.ToResponseDto).ToList(),
        };
    }

    public Product ToEntity(CreateProductDto dto, UploadedImageDto mainImage,
        ICollection<UploadedImageDto> detailImages, string productCode)
    {
        return new Product
        {
            ProductCode = productCode,
            ProductName = dto.ProductName,
            Category = dto.Category,
            ImageUrl = mainImage?.ImageUrl,
            CostPrice = dto.CostPrice,
            MarkupPercentage = dto.MarkupPercentage,
            InStock = dto.Stock,
            Description = dto.Description,
            DetailImages = detailImages.Select(imageMapper.ToEntity).ToList(),
        };
    }
}