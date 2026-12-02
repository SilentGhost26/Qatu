using qatu.application.dto;
using qatu.application.mapper;
using Qatu.Domain.Entities;

namespace qatu.tests.unit.application.mapper;

public class ImageMapperTests
{
    private readonly ImageMapper _mapper = new();

    [Fact]
    public void ToEntity_MapsUrlPublicIdAndPosition()
    {
        var dto = new UploadedImageDto { ImageUrl = "https://img/1.png", PublicId = "pub-1", Position = 2 };

        var result = _mapper.ToEntity(dto);

        Assert.Equal("https://img/1.png", result.ImageUrl);
        Assert.Equal("pub-1", result.PublicId);
        Assert.Equal(2, result.Position);
        Assert.Equal(0, result.Id);
        Assert.Equal(Guid.Empty, result.ProductId);
    }

    [Fact]
    public void ToResponseDto_MapsIdUrlAndPosition_WithoutExposingPublicId()
    {
        var image = new ProductImage { Id = 7, ImageUrl = "https://img/7.png", PublicId = "pub-7", Position = 3 };

        var result = _mapper.ToResponseDto(image);

        Assert.Equal(7, result.Id);
        Assert.Equal("https://img/7.png", result.ImageUrl);
        Assert.Equal(3, result.Position);
    }
}