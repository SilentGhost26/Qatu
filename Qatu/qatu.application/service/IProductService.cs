using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.domain.model;
using Qatu.Domain.Enums;

namespace qatu.application.service;

public interface IProductService
{
    /// <summary>Builds a deferred query of customer catalog data ordered by name and identifier.</summary>
    /// <param name="searchTerm">The optional product name or code to match.</param>
    /// <returns>The projected, unpaged catalog query.</returns>
    IQueryable<ProductCustomerResponseDto> QueryCatalog(string? searchTerm);

    Task<PagedResponse<ProductCustomerResponseDto>> SearchAsync(
        ProductSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<ProductCustomerResponseDto>> GetByPaginationAsync(int pageNumber, int pageSize,
        ProductCategory? category = null, CancellationToken cancellationToken = default);

    Task<ICollection<ProductCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default);

    Task<ProductResponseDto> SaveProductAsync(CreateProductDto productDto, string firebaseId,
        CancellationToken cancellationToken = default);
    
    Task RemoveProductByIdAsync(Guid productId,string firebaseId, CancellationToken cancellationToken = default);

    Task<ProductResponseDto> UpdateProductAsync(UpdateProductDto productDto, string firebaseId, Guid productId,
        CancellationToken cancellationToken = default);

    Task<ProductResponseDto> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);

    /// <summary>Gets an active product owned by the authenticated salesperson.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="firebaseId">The authenticated user's Firebase identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The product response for the owner.</returns>
    /// <exception cref="NotFoundException">The salesperson or active product does not exist.</exception>
    /// <exception cref="ForbiddenException">The product belongs to another salesperson.</exception>
    Task<ProductResponseDto> GetOwnedByIdAsync(Guid productId, string firebaseId,
        CancellationToken cancellationToken = default);

    Task<ICollection<ProductCustomerResponseDto>> GetBySalespersonIdAsync(Guid salespersonId,
        CancellationToken cancellationToken = default);
    
    Task<ICollection<ProductResponseDto>> GetByFirebaseIdAsync(string firebaseId,
        CancellationToken cancellationToken = default);

    /// <summary>Gets products related to the specified product.</summary>
    /// <param name="productId">The product being viewed.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>Up to four related products; fewer only if the catalog has fewer.</returns>
    /// <exception cref="NotFoundException">The product does not exist.</exception>
    Task<ICollection<ProductCustomerResponseDto>> GetRecommendationsAsync(Guid productId,
        CancellationToken cancellationToken = default);
}