using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using Qatu.Domain.Entities;
using qatu.domain.model;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.application.service.impl;

/// <summary>Coordinates product queries and salesperson-owned product management.</summary>
/// <param name="productRepository">The product persistence operations.</param>
/// <param name="imageService">The product image storage operations.</param>
/// <param name="salespersonRepository">The salesperson identity lookups.</param>
/// <param name="productMapper">The product response mappings.</param>
public class ProductServiceImpl(IProductRepository productRepository,
    IImageService imageService,
    ISalespersonRepository salespersonRepository,
    ProductMapper productMapper) : IProductService
{

    private const int MaxPageSize = 100;
    private const int RecommendationsCount = 4;

    /// <summary>Builds a deferred customer catalog query with stable default ordering.</summary>
    /// <param name="searchTerm">The optional product name or code to match.</param>
    /// <returns>The projected, unpaged catalog query.</returns>
    public IQueryable<ProductCustomerResponseDto> QueryCatalog(string? searchTerm)
    {
        return productMapper.ProjectToCustomerResponse(productRepository.QueryCatalog(searchTerm))
            .OrderBy(product => product.ProductName)
            .ThenBy(product => product.Id);
    }

    public async Task<PagedResponse<ProductCustomerResponseDto>> SearchAsync(
        ProductSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var result = await productRepository.SearchAsync(criteria, cancellationToken);

        return new PagedResponse<ProductCustomerResponseDto>
        {
            Items = result.Items.Select(productMapper.ToCustomerResponseDto).ToArray(),
            PageNumber = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalCount,
            TotalPages = (int)Math.Ceiling(result.TotalCount / (double)result.PageSize)
        };
    }
    
    public async Task<PagedResponse<ProductCustomerResponseDto>> GetByPaginationAsync(int pageNumber, int pageSize, ProductCategory? category = null, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            throw new InvalidStructureException("PageNumber must be greater than or equal to 1");

        if (pageSize is < 1 or > MaxPageSize)
            throw new InvalidStructureException($"PageSize must be between 1 and {MaxPageSize}");

        var products = await productRepository.GetByPagination(pageNumber, pageSize, category, cancellationToken);
        var totalItems = await productRepository.CountAsync(category, cancellationToken);
        
        return new PagedResponse<ProductCustomerResponseDto>
        {
            Items = products.Select(productMapper.ToCustomerResponseDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize)
        };
    }

    public Task<ICollection<ProductCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        ICollection<ProductCategory> categories = Enum
            .GetValues<ProductCategory>()
            .ToList();

        return Task.FromResult(categories);
    }

    public async Task<ProductResponseDto> SaveProductAsync(CreateProductDto productDto, string firebaseId, CancellationToken cancellationToken = default)
    {
        ValidateCreateDtoStructure(productDto);
        var salesperson = await salespersonRepository.GetByFirebaseIdAsync(firebaseId, cancellationToken);
        if (salesperson is null) throw new NotFoundException("salesperson not found");
        var mainImage = await imageService.SaveImageAsync(productDto.MainImage, cancellationToken);
        ICollection<UploadedImageDto> detailImages =
            await Task.WhenAll(
                productDto.DetailImages.Select(item => imageService.SaveImageAsync(item, cancellationToken)));

        int counter = 1;
        foreach (var image in detailImages)
        {
            image.Position = counter++;
        }
        
        var productId = Guid.CreateVersion7();
        var productCode = $"QAT-{productId:N}".ToUpperInvariant();
        var product = productMapper.ToEntity(productDto, mainImage, detailImages, productCode);
        product.Id = productId;
        product.SalespersonId = salesperson.Id;
        try
        {
            return productMapper.ToResponseDto(await productRepository.SaveAsync(product, cancellationToken));
        }
        catch (Exception)
        {
            foreach (var image in detailImages)
            {
                await imageService.RemoveImageAsync(image.PublicId, cancellationToken);
            }
            throw;
        }
    }

    /// <summary>Removes an active product owned by the authenticated salesperson.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="firebaseId">The authenticated user's Firebase identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>A task representing the removal.</returns>
    /// <exception cref="NotFoundException">The salesperson or active product does not exist.</exception>
    /// <exception cref="ForbiddenException">The product belongs to another salesperson.</exception>
    public async Task RemoveProductByIdAsync(Guid productId, string firebaseId, CancellationToken cancellationToken = default)
    {
        var product = await GetOwnedProductAsync(productId, firebaseId, cancellationToken);

        await productRepository.RemoveAsync(product, cancellationToken);
    }

    /// <summary>Updates an active product owned by the authenticated salesperson.</summary>
    /// <param name="productDto">The updated product fields.</param>
    /// <param name="firebaseId">The authenticated user's Firebase identifier.</param>
    /// <param name="productId">The product identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated product response.</returns>
    /// <exception cref="InvalidStructureException">The product fields are invalid.</exception>
    /// <exception cref="NotFoundException">The salesperson or active product does not exist.</exception>
    /// <exception cref="ForbiddenException">The product belongs to another salesperson.</exception>
    public async Task<ProductResponseDto> UpdateProductAsync(UpdateProductDto productDto, string firebaseId, Guid productId,
        CancellationToken cancellationToken = default)
    {
        ValidateUpdateDtoStructure(productDto);
        var product = await GetOwnedProductAsync(productId, firebaseId, cancellationToken);

        product.ProductName = productDto.ProductName.Trim();
        product.Category = productDto.Category;
        product.CostPrice = productDto.CostPrice;
        product.MarkupPercentage = productDto.MarkupPercentage;
        product.InStock = productDto.Stock;
        product.Description = productDto.Description.Trim();

        var updatedProduct = await productRepository.UpdateAsync(product, cancellationToken);
        return productMapper.ToResponseDto(updatedProduct);
    }

    public async Task<ProductResponseDto> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.Deleted) throw new NotFoundException("product not found");

        return productMapper.ToResponseDto(product);
    }

    public async Task<ICollection<ProductCustomerResponseDto>> GetRecommendationsAsync( Guid productId, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.Deleted) throw new NotFoundException("product not found");

        var related = await productRepository.GetRelatedAsync(product, RecommendationsCount, cancellationToken);
        return related.Select(productMapper.ToCustomerResponseDto).ToList();
    }

    /// <inheritdoc />
    public async Task<ProductResponseDto> GetOwnedByIdAsync(
        Guid productId, string firebaseId, CancellationToken cancellationToken = default)
    {
        var product = await GetOwnedProductAsync(productId, firebaseId, cancellationToken);
        return productMapper.ToResponseDto(product);
    }

    public async Task<ICollection<ProductCustomerResponseDto>> GetBySalespersonIdAsync(Guid salespersonId,
        CancellationToken cancellationToken = default)
    {
        var salesperson = await salespersonRepository.GetByIdAsync(salespersonId, cancellationToken);
        if (salesperson is null) throw new NotFoundException("salesperson not found");

        var products = await productRepository.GetBySalespersonIdAsync(salesperson.Id, cancellationToken);
        return products
            .Where(product => !product.Deleted)
            .Select(productMapper.ToCustomerResponseDto)
            .ToList();
    }

    public async Task<ICollection<ProductResponseDto>> GetByFirebaseIdAsync(string firebaseId, CancellationToken cancellationToken = default)
    {
        var salesperson = await GetSalespersonByFirebaseIdAsync(firebaseId, cancellationToken);
        var products = await productRepository.GetBySalespersonIdAsync(salesperson.Id, cancellationToken);

        return products
            .Where(product => !product.Deleted)
            .Select(productMapper.ToResponseDto)
            .ToList();
    }

    private static void ValidateCreateDtoStructure(CreateProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ProductName)) throw new InvalidStructureException("productName is mandatory");
        if (string.IsNullOrWhiteSpace(dto.Description)) throw new InvalidStructureException("Description is mandatory");
        if (!Enum.IsDefined(dto.Category)) throw new InvalidStructureException("Category must be a valid value");
        if (dto.CostPrice <= 0) throw new InvalidStructureException("Cost price  must be greater than zero");
        if (dto.MarkupPercentage <= 0)
            throw new InvalidStructureException("MarkupPercentage must be greater than zero");
        if (dto.Stock <= 0) throw new InvalidStructureException("Stock must be greater than zero");
    }

    private static void ValidateUpdateDtoStructure(UpdateProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ProductName)) throw new InvalidStructureException("productName is mandatory");
        if (string.IsNullOrWhiteSpace(dto.Description)) throw new InvalidStructureException("Description is mandatory");
        if (!Enum.IsDefined(dto.Category)) throw new InvalidStructureException("Category must be a valid value");
        if (dto.CostPrice <= 0) throw new InvalidStructureException("Cost price must be greater than zero");
        if (dto.MarkupPercentage <= 0)
            throw new InvalidStructureException("MarkupPercentage must be greater than zero");
        if (dto.Stock <= 0) throw new InvalidStructureException("Stock must be greater than zero");
    }

    /// <summary>Loads an active product and verifies that it belongs to the authenticated salesperson.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="firebaseId">The authenticated user's Firebase identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The product owned by the authenticated salesperson.</returns>
    /// <exception cref="NotFoundException">The salesperson or active product does not exist.</exception>
    /// <exception cref="ForbiddenException">The product belongs to another salesperson.</exception>
    private async Task<Product> GetOwnedProductAsync(
        Guid productId,
        string firebaseId,
        CancellationToken cancellationToken)
    {
        var salesperson = await GetSalespersonByFirebaseIdAsync(firebaseId, cancellationToken);
        var product = await productRepository.GetByIdAsync(productId, cancellationToken);
        if (product is null || product.Deleted)
            throw new NotFoundException("product not found");
        if (product.SalespersonId != salesperson.Id)
            throw new ForbiddenException("You do not have permission to manage this product.");

        return product;
    }

    private async Task<QatuSalesperson> GetSalespersonByFirebaseIdAsync(
        string firebaseId,
        CancellationToken cancellationToken)
    {
        var salesperson = await salespersonRepository.GetByFirebaseIdAsync(firebaseId, cancellationToken);
        return salesperson ?? throw new NotFoundException("salesperson not found");
    }

}
