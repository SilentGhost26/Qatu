using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.model;

namespace qatu.domain.repository;

public interface IProductRepository
{
    /// <summary>Builds a deferred query over active catalog products.</summary>
    /// <param name="searchTerm">The optional product name or code to match.</param>
    /// <returns>The unpaged product query.</returns>
    IQueryable<Product> QueryCatalog(string? searchTerm);

    Task<ProductSearchResult> SearchAsync(
        ProductSearchCriteria criteria,
        CancellationToken cancellationToken = default);

    Task<ICollection<Product>> GetByPagination(int pageNumber, int pageSize, ProductCategory? category = null,
        CancellationToken cancellationToken = default);
    Task<int> CountAsync(ProductCategory? category = null, CancellationToken cancellationToken = default);
    Task<Product> SaveAsync(Product product, CancellationToken cancellationToken = default);
    Task RemoveAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product> UpdateAsync(Product product, CancellationToken cancellationToken = default);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ICollection<Product>> GetBySalespersonIdAsync(Guid salespersonId, CancellationToken cancellationToken = default);

    /// <summary>Gets products related to a source product by name keywords and category, completed with other products.</summary>
    /// <param name="source">The product being viewed.</param>
    /// <param name="count">The number of products to return.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>Up to <paramref name="count"/> active products, excluding the source product.</returns>
    Task<ICollection<Product>> GetRelatedAsync(Product source, int count,
        CancellationToken cancellationToken = default);
}
