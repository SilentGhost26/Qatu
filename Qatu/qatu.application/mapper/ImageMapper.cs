using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;

public class ImageMapper
{
    public ProductImage ToEntity(UploadedImageDto dto)
    {
        return new ProductImage
        {
            ImageUrl = dto.ImageUrl,
            PublicId = dto.PublicId,
            Position = dto.Position,
        };
    }

    public ImageResponseDto ToResponseDto(ProductImage image)
    {
        return new ImageResponseDto
        {
            Id = image.Id,
            ImageUrl = image.ImageUrl,
            Position = image.Position,
        };
    }
}