using Qatu.Domain.Enums;

namespace qatu.domain.model;

/// <summary>
/// Defines validated filters, pagination, and ordering for catalog searches.
/// </summary>
public sealed class ProductSearchCriteria
{
    /// <summary>
    /// Validates the search filters and resolves the requested ordering.
    /// </summary>
    /// <param name="searchTerm">The product name or code to match.</param>
    /// <param name="category">The optional product category.</param>
    /// <param name="minPrice">The optional minimum sale price.</param>
    /// <param name="maxPrice">The optional maximum sale price.</param>
    /// <param name="page">The one-based page number.</param>
    /// <param name="pageSize">The page size, between 1 and 100.</param>
    /// <param name="sortBy">The sort field: name, price, or createdOn. Defaults to name.</param>
    /// <param name="sortDirection">The direction: asc or desc. Defaults to asc.</param>
    /// <param name="offset">The optional exact number of products to skip, overriding page-based pagination.</param>
    /// <exception cref="ArgumentException">A filter or sort value is unsupported or the price range is invalid.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A price, pagination, or offset value is outside its supported range.</exception>
    public ProductSearchCriteria(
        string? searchTerm,
        string? category,
        decimal? minPrice,
        decimal? maxPrice,
        int page,
        int pageSize,
        string? sortBy = null,
        string? sortDirection = null,
        int? offset = null)
    {
        if (minPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minPrice), "Minimum price cannot be negative.");
        }

        if (maxPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxPrice), "Maximum price cannot be negative.");
        }

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
        {
            throw new ArgumentException("Minimum price cannot exceed maximum price.");
        }

        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 100.");
        }

        if ((long)(page - 1) * pageSize > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "The requested page exceeds the supported result range.");
        }

        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "Offset cannot be negative.");
        }

        Offset = offset ?? (page - 1) * pageSize;
        SearchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
        if (!string.IsNullOrWhiteSpace(category))
        {
            if (!Enum.TryParse<ProductCategory>(category.Trim(), true, out var parsedCategory) ||
                !Enum.IsDefined(parsedCategory))
            {
                throw new ArgumentException("The selected category is not supported.", nameof(category));
            }

            Category = parsedCategory;
        }

        MinPrice = minPrice;
        MaxPrice = maxPrice;
        Page = page;
        PageSize = pageSize;
        SortBy = sortBy?.Trim().ToLowerInvariant() switch
        {
            null or "name" => ProductSortField.Name,
            "price" => ProductSortField.Price,
            "createdon" => ProductSortField.CreatedOn,
            _ => throw new ArgumentException("SortBy must be name, price, or createdOn.", nameof(sortBy))
        };
        SortDirection = sortDirection?.Trim().ToLowerInvariant() switch
        {
            null or "asc" => Qatu.Domain.Enums.SortDirection.Asc,
            "desc" => Qatu.Domain.Enums.SortDirection.Desc,
            _ => throw new ArgumentException("SortDirection must be asc or desc.", nameof(sortDirection))
        };
    }

    public string? SearchTerm { get; }
    public ProductCategory? Category { get; }
    public decimal? MinPrice { get; }
    public decimal? MaxPrice { get; }
    public int Page { get; }
    public int PageSize { get; }

    /// <summary>The exact number of matching products to skip.</summary>
    public int Offset { get; }
    public ProductSortField SortBy { get; }
    public SortDirection SortDirection { get; }
}