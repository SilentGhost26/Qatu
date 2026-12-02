using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service;
using qatu.application.service.impl;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class ProductServiceImplTests
{
    private readonly Mock<IProductRepository> _repository = new();
    private readonly Mock<IImageService> _imageService = new();
    private readonly Mock<ISalespersonRepository> _salespersonRepository = new();
    private readonly ProductServiceImpl _service;

    public ProductServiceImplTests()
    {
        _service = new ProductServiceImpl(
            _repository.Object,
            _imageService.Object,
            _salespersonRepository.Object,
            new ProductMapper(new ImageMapper()));
    }

    [Fact]
    public void QueryCatalog_ProjectsSalePriceAndOrdersByNameThenIdentifier()
    {
        var first = CreateProduct("FIRST", "Same name", 80m, 4);
        first.Id = Guid.Parse("00000000-0000-0000-0000-000000000001");
        first.MarkupPercentage = 25m;
        first.CreatedOn = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var second = CreateProduct("SECOND", "Same name", 20m, 2);
        second.Id = Guid.Parse("00000000-0000-0000-0000-000000000002");
        _repository.Setup(repository => repository.QueryCatalog("tea"))
            .Returns(new[] { second, first }.AsQueryable());

        var items = _service.QueryCatalog("tea").ToArray();

        Assert.Equal(new[] { first.Id, second.Id }, items.Select(item => item.Id));
        Assert.Equal(100m, items[0].Price);
        Assert.Equal(items[0].Price, items[0].SalePrice);
        Assert.Equal(first.CreatedOn, items[0].CreatedOn);
    }

    [Fact]
    public async Task SearchAsync_MapsProductsAndReturnsSearchPaginationMetadata()
    {
        var product = CreateProduct("PROD-001", "First product", 80m, 4);
        product.MarkupPercentage = 25m;
        var criteria = new qatu.domain.model.ProductSearchCriteria(
            " first ",
            "General",
            90m,
            110m,
            2,
            5);
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _repository
            .Setup(repository => repository.SearchAsync(criteria, token))
            .ReturnsAsync(new qatu.domain.model.ProductSearchResult([product], 7, 2, 5));

        var result = await _service.SearchAsync(criteria, token);

        var item = Assert.Single(result.Items);
        Assert.Equal(product.Id, item.Id);
        Assert.Equal("PROD-001", item.ProductCode);
        Assert.Equal("First product", item.ProductName);
        Assert.Equal(ProductCategory.General, item.Category);
        Assert.Equal(100m, item.Price);
        Assert.Equal(80m, item.CostPrice);
        Assert.Equal(product.Description, item.Description);
        Assert.Equal(4, item.InStock);
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(5, result.PageSize);
        Assert.Equal(7, result.TotalItems);
        Assert.Equal(2, result.TotalPages);
        _repository.Verify(repository => repository.SearchAsync(criteria, token), Times.Once);
    }

    [Fact]
    public async Task GetByPaginationAsync_WithoutCategory_ReturnsMappedPageAndMetadata()
    {
        var products = new List<Product>
        {
            CreateProduct("PROD-001", "First product", 10m, 4),
            CreateProduct("PROD-002", "Second product", 25m, 7)
        };
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _repository
            .Setup(repository => repository.GetByPagination(2, 2, null, token))
            .ReturnsAsync(products);
        _repository
            .Setup(repository => repository.CountAsync(null, token))
            .ReturnsAsync(5);

        var result = await _service.GetByPaginationAsync(2, 2, null, token);

        Assert.Equal(2, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalItems);
        Assert.Equal(3, result.TotalPages);
        Assert.Collection(
            result.Items,
            item =>
            {
                Assert.Equal("PROD-001", item.ProductCode);
                Assert.Equal("First product", item.ProductName);
                Assert.Equal(10m, item.CostPrice);
                Assert.Equal(4, item.InStock);
            },
            item => Assert.Equal("PROD-002", item.ProductCode));
        _repository.Verify(repository => repository.CountAsync(null, token), Times.Once);
    }

    [Fact]
    public async Task GetByPaginationAsync_WithCategory_UsesCategoryForPageAndCount()
    {
        var product = CreateProduct("PROD-001", "General product", 12m, 3);
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;

        _repository
            .Setup(repository => repository.GetByPagination(
                1, 10, ProductCategory.General, token))
            .ReturnsAsync([product]);
        _repository
            .Setup(repository => repository.CountAsync(ProductCategory.General, token))
            .ReturnsAsync(1);

        var result = await _service.GetByPaginationAsync(
            1, 10, ProductCategory.General, token);

        Assert.Single(result.Items);
        Assert.Equal(1, result.TotalItems);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(ProductCategory.General, result.Items.Single().Category);
        _repository.Verify(
            repository => repository.GetByPagination(
                1, 10, ProductCategory.General, token),
            Times.Once);
        _repository.Verify(
            repository => repository.CountAsync(ProductCategory.General, token),
            Times.Once);
    }

    [Fact]
    public async Task GetByPaginationAsync_WithNoResults_ReturnsEmptyPageMetadata()
    {
        _repository
            .Setup(repository => repository.GetByPagination(
                1, 10, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _repository
            .Setup(repository => repository.CountAsync(
                null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(0);

        var result = await _service.GetByPaginationAsync(1, 10);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalItems);
        Assert.Equal(0, result.TotalPages);
    }

    [Fact]
    public async Task GetCategoriesAsync_ReturnsAllProductCategories()
    {
        var expectedCategories = new[]
        {
            ProductCategory.General,
            ProductCategory.Technology,
            ProductCategory.Home,
            ProductCategory.Cloth
        };

        var result = await _service.GetCategoriesAsync();

        // Verify the public result explicitly so an accidentally omitted category
        // is detected even if the enum and service implementation change separately.
        Assert.Equal(expectedCategories, result);
    }

    [Fact]
    public async Task GetCategoriesAsync_ReturnsDistinctCategoriesWithoutQueryingRepository()
    {
        using var cancellation = new CancellationTokenSource();

        var result = await _service.GetCategoriesAsync(cancellation.Token);

        // Categories are enum metadata; obtaining them must not depend on persistence.
        Assert.Equal(result.Count, result.Distinct().Count());
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveProductAsync_WithValidData_GeneratesCodeUploadsImagesAndSavesProduct()
    {
        const string firebaseId = "firebase-salesperson";
        var salesperson = CreateSalesperson();
        var dto = CreateProductDto();
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        Product? savedProduct = null;

        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(firebaseId, token))
            .ReturnsAsync(salesperson);
        _imageService
            .Setup(service => service.SaveImageAsync(dto.MainImage, token))
            .ReturnsAsync(new UploadedImageDto
            {
                ImageUrl = "https://images.test/main.jpg",
                PublicId = "products/main"
            });
        _imageService
            .Setup(service => service.SaveImageAsync(dto.DetailImages.Single(), token))
            .ReturnsAsync(new UploadedImageDto
            {
                ImageUrl = "https://images.test/detail.jpg",
                PublicId = "products/detail",
                Position = 1
            });
        _repository
            .Setup(repository => repository.SaveAsync(It.IsAny<Product>(), token))
            .Callback<Product, CancellationToken>((product, _) => savedProduct = product)
            .ReturnsAsync((Product product, CancellationToken _) => product);

        var result = await _service.SaveProductAsync(dto, firebaseId, token);

        Assert.NotNull(savedProduct);
        Assert.NotEqual(Guid.Empty, savedProduct.Id);
        Assert.Equal($"QAT-{savedProduct.Id:N}".ToUpperInvariant(), savedProduct.ProductCode);
        Assert.Equal(salesperson.Id, savedProduct.SalespersonId);
        Assert.Equal("https://images.test/main.jpg", savedProduct.ImageUrl);
        Assert.Single(savedProduct.DetailImages);
        Assert.Equal(20m, savedProduct.ProfitMarginPercentage);
        Assert.Equal(savedProduct.Id, result.Id);
        Assert.Equal(savedProduct.ProductCode, result.ProductCode);
        Assert.Equal(25m, result.MarkupPercentage);
        Assert.Equal(20m, result.ProfitMarginPercentage);
        _imageService.Verify(service => service.SaveImageAsync(
            It.IsAny<ImageDto>(), token), Times.Exactly(2));
        _repository.Verify(repository => repository.SaveAsync(savedProduct, token), Times.Once);
    }

    [Fact]
    public async Task SaveProductAsync_WhenSalespersonDoesNotExist_DoesNotUploadOrPersist()
    {
        var dto = CreateProductDto();
        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                "unknown", It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuSalesperson?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.SaveProductAsync(dto, "unknown"));

        Assert.Equal("salesperson not found", exception.Message);
        _imageService.VerifyNoOtherCalls();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveProductAsync_WithInvalidStructure_FailsBeforeQueryingDependencies()
    {
        var dto = CreateProductDto();
        dto.MarkupPercentage = 0m;

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.SaveProductAsync(dto, "firebase-salesperson"));

        Assert.Equal("MarkupPercentage must be greater than zero", exception.Message);
        _salespersonRepository.VerifyNoOtherCalls();
        _imageService.VerifyNoOtherCalls();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateProductAsync_ForOwnedProduct_UpdatesFieldsAndRecalculatesMargin()
    {
        const string firebaseId = "firebase-salesperson";
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Original", 50m, 2);
        product.SalespersonId = salesperson.Id;
        var dto = new UpdateProductDto
        {
            ProductName = "  Updated product  ",
            Category = ProductCategory.Technology,
            CostPrice = 80m,
            MarkupPercentage = 25m,
            Stock = 8,
            Description = "  Updated description  "
        };

        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                firebaseId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);
        _repository
            .Setup(repository => repository.GetByIdAsync(
                product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _repository
            .Setup(repository => repository.UpdateAsync(
                product, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var result = await _service.UpdateProductAsync(dto, firebaseId, product.Id);

        Assert.Equal("Updated product", product.ProductName);
        Assert.Equal(ProductCategory.Technology, product.Category);
        Assert.Equal(80m, product.CostPrice);
        Assert.Equal(25m, product.MarkupPercentage);
        Assert.Equal(20m, product.ProfitMarginPercentage);
        Assert.Equal(8, product.InStock);
        Assert.Equal("Updated description", product.Description);
        Assert.Equal(20m, result.ProfitMarginPercentage);
        _repository.Verify(repository => repository.UpdateAsync(
            product, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateProductAsync_ForAnotherSalespersonsProduct_ThrowsForbiddenWithoutUpdating()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Original", 50m, 2);
        product.SalespersonId = Guid.NewGuid();
        var dto = CreateUpdateProductDto();
        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                "owner", It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);
        _repository
            .Setup(repository => repository.GetByIdAsync(
                product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var exception = await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.UpdateProductAsync(dto, "owner", product.Id));

        Assert.Equal("You do not have permission to manage this product.", exception.Message);
        Assert.Equal("Original", product.ProductName);
        Assert.Equal(50m, product.CostPrice);
        _repository.Verify(repository => repository.UpdateAsync(
            It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveProductByIdAsync_ForAnotherSalespersonsProduct_ThrowsForbiddenWithoutRemoving()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Another seller's product", 50m, 2);
        product.SalespersonId = Guid.NewGuid();
        _salespersonRepository.Setup(repository => repository.GetByFirebaseIdAsync(
            "salesperson-uid", It.IsAny<CancellationToken>())).ReturnsAsync(salesperson);
        _repository.Setup(repository => repository.GetByIdAsync(
            product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.RemoveProductByIdAsync(product.Id, "salesperson-uid"));

        _repository.Verify(repository => repository.RemoveAsync(
            It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UpdateProductAsync_ForMissingOrDeletedProduct_ThrowsNotFoundWithoutUpdating(bool deleted)
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Unavailable product", 50m, 2);
        product.Deleted = deleted;
        _salespersonRepository.Setup(repository => repository.GetByFirebaseIdAsync(
            "salesperson-uid", It.IsAny<CancellationToken>())).ReturnsAsync(salesperson);
        _repository.Setup(repository => repository.GetByIdAsync(
            product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(deleted ? product : null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.UpdateProductAsync(
            CreateUpdateProductDto(), "salesperson-uid", product.Id));

        _repository.Verify(repository => repository.UpdateAsync(
            It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveProductByIdAsync_ForOwnedProduct_RemovesProduct()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Owned product", 10m, 2);
        product.SalespersonId = salesperson.Id;
        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                "owner", It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);
        _repository
            .Setup(repository => repository.GetByIdAsync(
                product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        await _service.RemoveProductByIdAsync(product.Id, "owner");

        _repository.Verify(repository => repository.RemoveAsync(
            product, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveProductByIdAsync_ForDeletedProduct_ReturnsNotFoundWithoutRemovingAgain()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("PROD-001", "Deleted product", 10m, 2);
        product.SalespersonId = salesperson.Id;
        product.Deleted = true;
        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                "owner", It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);
        _repository
            .Setup(repository => repository.GetByIdAsync(
                product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.RemoveProductByIdAsync(product.Id, "owner"));

        _repository.Verify(repository => repository.RemoveAsync(
            It.IsAny<Product>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetOwnedByIdAsync_ForOwnedProduct_ReturnsDetailsWithoutWriting()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("OWNED-001", "Owned product", 80m, 3);
        product.SalespersonId = salesperson.Id;
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _salespersonRepository.Setup(repository => repository.GetByFirebaseIdAsync("owner-uid", token))
            .ReturnsAsync(salesperson);
        _repository.Setup(repository => repository.GetByIdAsync(product.Id, token)).ReturnsAsync(product);

        var result = await _service.GetOwnedByIdAsync(product.Id, "owner-uid", token);

        Assert.Equal(product.Id, result.Id);
        Assert.Equal(product.SalespersonId, result.SalespersonId);
        Assert.Equal("Owned product", result.ProductName);
        _salespersonRepository.Verify(repository => repository.GetByFirebaseIdAsync("owner-uid", token), Times.Once);
        _repository.Verify(repository => repository.GetByIdAsync(product.Id, token), Times.Once);
        _salespersonRepository.VerifyNoOtherCalls();
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetOwnedByIdAsync_ForAnotherSalespersonsProduct_ThrowsForbidden()
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("OTHER-001", "Another seller's product", 80m, 3);
        product.SalespersonId = Guid.NewGuid();
        _salespersonRepository.Setup(repository => repository.GetByFirebaseIdAsync(
            "requester-uid", It.IsAny<CancellationToken>())).ReturnsAsync(salesperson);
        _repository.Setup(repository => repository.GetByIdAsync(
            product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(product);

        await Assert.ThrowsAsync<ForbiddenException>(
            () => _service.GetOwnedByIdAsync(product.Id, "requester-uid"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task GetOwnedByIdAsync_ForMissingOrDeletedProduct_ThrowsNotFound(bool deleted)
    {
        var salesperson = CreateSalesperson();
        var product = CreateProduct("MISSING-001", "Unavailable product", 80m, 3);
        product.Deleted = deleted;
        _salespersonRepository.Setup(repository => repository.GetByFirebaseIdAsync(
            "owner-uid", It.IsAny<CancellationToken>())).ReturnsAsync(salesperson);
        _repository.Setup(repository => repository.GetByIdAsync(
            product.Id, It.IsAny<CancellationToken>())).ReturnsAsync(deleted ? product : null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetOwnedByIdAsync(product.Id, "owner-uid"));
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductExists_ReturnsSensitivePricingInformation()
    {
        var product = CreateProduct("PROD-001", "Product", 80m, 3);
        product.MarkupPercentage = 25m;
        product.SalespersonId = Guid.NewGuid();
        _repository
            .Setup(repository => repository.GetByIdAsync(
                product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);

        var result = await _service.GetByIdAsync(product.Id);

        Assert.Equal(80m, result.CostPrice);
        Assert.Equal(25m, result.MarkupPercentage);
        Assert.Equal(20m, result.ProfitMarginPercentage);
        Assert.Equal(product.SalespersonId, result.SalespersonId);
    }

    [Fact]
    public async Task GetByFirebaseIdAsync_ReturnsOnlyActiveProductsOwnedBySalesperson()
    {
        var salesperson = CreateSalesperson();
        var active = CreateProduct("PROD-001", "Active", 10m, 2);
        active.SalespersonId = salesperson.Id;
        var deleted = CreateProduct("PROD-002", "Deleted", 20m, 1);
        deleted.SalespersonId = salesperson.Id;
        deleted.Deleted = true;
        _salespersonRepository
            .Setup(repository => repository.GetByFirebaseIdAsync(
                "owner", It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);
        _repository
            .Setup(repository => repository.GetBySalespersonIdAsync(
                salesperson.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync([active, deleted]);

        var result = await _service.GetByFirebaseIdAsync("owner");

        var item = Assert.Single(result);
        Assert.Equal(active.Id, item.Id);
        Assert.Equal(active.ProductCode, item.ProductCode);
    }

    [Fact]
    public async Task GetBySalespersonIdAsync_WhenSalespersonDoesNotExist_DoesNotQueryProducts()
    {
        var salespersonId = Guid.NewGuid();
        _salespersonRepository
            .Setup(repository => repository.GetByIdAsync(
                salespersonId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuSalesperson?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(
            () => _service.GetBySalespersonIdAsync(salespersonId));

        Assert.Equal("salesperson not found", exception.Message);
        _repository.Verify(repository => repository.GetBySalespersonIdAsync(
            It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(0, 10, "PageNumber must be greater than or equal to 1")]
    [InlineData(-1, 10, "PageNumber must be greater than or equal to 1")]
    [InlineData(1, 0, "PageSize must be between 1 and 100")]
    [InlineData(1, -1, "PageSize must be between 1 and 100")]
    [InlineData(1, 101, "PageSize must be between 1 and 100")]
    public async Task GetByPaginationAsync_WithInvalidParameters_ThrowsWithoutQueryingRepository(
        int pageNumber,
        int pageSize,
        string expectedMessage)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(
            () => _service.GetByPaginationAsync(pageNumber, pageSize));

        Assert.Equal(expectedMessage, exception.Message);
        _repository.VerifyNoOtherCalls();
    }

    private static Product CreateProduct(
        string code,
        string name,
        decimal costPrice,
        int inStock)
    {
        return new Product
        {
            Id = Guid.NewGuid(),
            ProductCode = code,
            ProductName = name,
            Category = ProductCategory.General,
            CostPrice = costPrice,
            InStock = inStock,
            Description = $"Description for {name}"
        };
    }

    private static QatuSalesperson CreateSalesperson()
    {
        return new QatuSalesperson
        {
            Id = Guid.NewGuid(),
            Address = "Test address",
            SellerType = SellerType.Individual
        };
    }

    private static CreateProductDto CreateProductDto()
    {
        return new CreateProductDto
        {
            ProductName = "Test product",
            Category = ProductCategory.General,
            MainImage = CreateImageDto("main.jpg"),
            CostPrice = 80m,
            MarkupPercentage = 25m,
            Stock = 5,
            Description = "Test description",
            DetailImages = [CreateImageDto("detail.jpg")]
        };
    }

    private static UpdateProductDto CreateUpdateProductDto()
    {
        return new UpdateProductDto
        {
            ProductName = "Updated product",
            Category = ProductCategory.Home,
            CostPrice = 20m,
            MarkupPercentage = 25m,
            Stock = 3,
            Description = "Updated description"
        };
    }

    private static ImageDto CreateImageDto(string fileName)
    {
        return new ImageDto
        {
            Content = new MemoryStream([1, 2, 3]),
            FileName = fileName,
            ContentType = "image/jpeg",
            Length = 3
        };
    }
}
