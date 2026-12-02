using qatu.application.dto;
using qatu.application.mapper;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.application.mapper;

public class ProductMapperTests
{
    private static readonly ProductCategory OtherCategory = Enum.GetValues<ProductCategory>()
        .First(category => category != ProductCategory.General);

    private readonly ProductMapper _mapper = new(new ImageMapper());

    [Fact]
    public void ToCustomerResponseDto_MapsFieldsAndCalculatedSalePrice()
    {
        var product = NewProduct();

        var result = _mapper.ToCustomerResponseDto(product);

        Assert.Equal(product.Id, result.Id);
        Assert.Equal(product.CreatedOn, result.CreatedOn);
        Assert.Equal("CODE-1", result.ProductCode);
        Assert.Equal("Product", result.ProductName);
        Assert.Equal(OtherCategory, result.Category);
        Assert.Equal("https://img/p.png", result.ImageUrl);
        Assert.Equal(10m, result.CostPrice);
        Assert.Equal(7, result.InStock);
        Assert.Equal("description test", result.Description);
        Assert.Equal(12.50m, result.SalePrice);
        Assert.Equal(result.SalePrice, result.Price);
        Assert.Equal(product.SalespersonId, result.SalespersonId);
    }

    [Fact]
    public void ToCustomerResponseDto_RoundsMidpointAwayFromZero()
    {
        var product = NewProduct();
        product.CostPrice = 10.10m; // 10.10 * 1.25 = 12.625

        Assert.Equal(12.63m, _mapper.ToCustomerResponseDto(product).SalePrice);
    }

    [Fact]
    public void ProjectToCustomerResponse_MapsEveryProductWithSalePrice()
    {
        var first = NewProduct();
        var second = NewProduct();
        second.CostPrice = 20m;
        second.MarkupPercentage = 50m;

        var result = _mapper.ProjectToCustomerResponse(new[] { first, second }.AsQueryable()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(12.50m, result[0].SalePrice);
        Assert.Equal(result[0].SalePrice, result[0].Price);
        Assert.Equal(30m, result[1].SalePrice);
        Assert.Equal(first.Id, result[0].Id);
        Assert.Equal(first.SalespersonId, result[0].SalespersonId);
    }

    [Fact]
    public void ProjectToCustomerResponse_WithEmptySource_ReturnsEmpty()
    {
        Assert.Empty(_mapper.ProjectToCustomerResponse(Enumerable.Empty<Product>().AsQueryable()).ToList());
    }

    [Fact]
    public void ToResponseDto_MapsPricingInputsAndProfitMargin()
    {
        var product = NewProduct();

        var result = _mapper.ToResponseDto(product);

        Assert.Equal(product.Id, result.Id);
        Assert.Equal("CODE-1", result.ProductCode);
        Assert.Equal("Product", result.ProductName);
        Assert.Equal(OtherCategory, result.Category);
        Assert.Equal(10m, result.CostPrice);
        Assert.Equal(25m, result.MarkupPercentage);
        Assert.Equal(20m, result.ProfitMarginPercentage);
        Assert.Equal(7, result.InStock);
        Assert.Equal(product.SalespersonId, result.SalespersonId);
    }

    [Fact]
    public void ToEntity_MapsDtoMainImageDetailImagesAndCode()
    {
        var dto = new CreateProductDto
        {
            ProductName = "New product",
            Category = OtherCategory,
            MainImage = NewImage(),
            CostPrice = 10m,
            MarkupPercentage = 25m,
            Stock = 4,
            Description = "desc"
        };
        var main = new UploadedImageDto { ImageUrl = "https://img/main.png", PublicId = "main" };
        var details = new List<UploadedImageDto>
        {
            new() { ImageUrl = "https://img/d1.png", PublicId = "d1", Position = 0 },
            new() { ImageUrl = "https://img/d2.png", PublicId = "d2", Position = 1 }
        };

        var result = _mapper.ToEntity(dto, main, details, "QATU-001");

        Assert.Equal("QATU-001", result.ProductCode);
        Assert.Equal("New product", result.ProductName);
        Assert.Equal(OtherCategory, result.Category);
        Assert.Equal("https://img/main.png", result.ImageUrl);
        Assert.Equal(10m, result.CostPrice);
        Assert.Equal(25m, result.MarkupPercentage);
        Assert.Equal(20m, result.ProfitMarginPercentage);
        Assert.Equal(4, result.InStock);
        Assert.Equal("desc", result.Description);
        Assert.Equal(new[] { "d1", "d2" }, result.DetailImages.Select(i => i.PublicId));
        Assert.Equal(new[] { 0, 1 }, result.DetailImages.Select(i => i.Position));
    }

    [Fact]
    public void ToEntity_WithoutMainImageOrDetails_LeavesImageUrlNullAndNoDetailImages()
    {
        var dto = new CreateProductDto
        {
            ProductName = "New product",
            Category = ProductCategory.General,
            MainImage = NewImage(),
            CostPrice = 1m,
            MarkupPercentage = 0m,
            Stock = 1,
            Description = "desc"
        };

        var result = _mapper.ToEntity(dto, null!, new List<UploadedImageDto>(), "QATU-002");

        Assert.Null(result.ImageUrl);
        Assert.Empty(result.DetailImages);
    }

    private static ImageDto NewImage() => new()
    {
        FileName = "photo.png",
        Content = new MemoryStream(new byte[] { 1, 2, 3 }),
        ContentType = "image/png",
        Length = 3
    };

    private static Product NewProduct() => new()
    {
        Id = Guid.NewGuid(),
        ProductCode = "CODE-1",
        ProductName = "Product",
        Category = OtherCategory,
        ImageUrl = "https://img/p.png",
        CostPrice = 10m,
        MarkupPercentage = 25m,
        InStock = 7,
        Description = "description test",
        SalespersonId = Guid.NewGuid(),
        CreatedOn = DateTimeOffset.UtcNow
    };
}