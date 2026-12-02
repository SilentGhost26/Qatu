using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.model;
using qatu.domain.repository;
using Qatu.Infrastructure.Persistence;
using System.Text.RegularExpressions;

namespace qatu.infrastructure.persistence.postgres.impl;

public class ProductRepositoryImpl(QatuDbContext dbContext) : IProductRepository
{
    /// <summary>Builds a deferred query over active catalog products.</summary>
    /// <param name="searchTerm">The optional product name or code to match.</param>
    /// <returns>The unpaged product query.</returns>
    public IQueryable<Product> QueryCatalog(string? searchTerm)
    {
        IQueryable<Product> query = dbContext.Products
            .AsNoTracking()
            .Where(product => !product.Deleted);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(product =>
                EF.Functions.ILike(product.ProductName, pattern) ||
                EF.Functions.ILike(product.ProductCode, pattern));
        }

        return query;
    }

    public async Task<ProductSearchResult> SearchAsync(
        ProductSearchCriteria criteria,
        CancellationToken cancellationToken = default)
    {
        var query = QueryCatalog(criteria.SearchTerm);

        if (criteria.Category.HasValue)
        {
            query = query.Where(product => product.Category == criteria.Category.Value);
        }

        if (criteria.MinPrice.HasValue)
        {
            query = query.Where(product =>
                product.CostPrice * (1m + product.MarkupPercentage / 100m) >= criteria.MinPrice.Value);
        }

        if (criteria.MaxPrice.HasValue)
        {
            query = query.Where(product =>
                product.CostPrice * (1m + product.MarkupPercentage / 100m) <= criteria.MaxPrice.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orderedQuery = (criteria.SortBy, criteria.SortDirection) switch
        {
            (ProductSortField.Name, SortDirection.Desc) => query.OrderByDescending(product => product.ProductName),
            (ProductSortField.Price, SortDirection.Asc) => query.OrderBy(product =>
                product.CostPrice * (1m + product.MarkupPercentage / 100m)),
            (ProductSortField.Price, SortDirection.Desc) => query.OrderByDescending(product =>
                product.CostPrice * (1m + product.MarkupPercentage / 100m)),
            (ProductSortField.CreatedOn, SortDirection.Asc) => query.OrderBy(product => product.CreatedOn),
            (ProductSortField.CreatedOn, SortDirection.Desc) => query.OrderByDescending(product => product.CreatedOn),
            _ => query.OrderBy(product => product.ProductName)
        };
        var items = await orderedQuery
            .ThenBy(product => product.Id)
            .Skip(criteria.Offset)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return new ProductSearchResult(items, totalCount, criteria.Page, criteria.PageSize);
    }

    /// <summary>
    /// Get a list of products through pagination
    /// </summary>
    /// <param name="pageNumber"></param> number of the page that will be retrieved
    /// <param name="pageSize"></param> the size of the page
    /// <param name="category"></param> if it's not null, a filter by the category of the product
    /// <param name="cancellationToken"></param>
    /// <returns>A collection of products</returns>
    public async Task<ICollection<Product>> GetByPagination(int pageNumber, int pageSize, ProductCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pageNumber),
                "Page number must be greater than zero.");
        }
        
        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than 0");
        }
        IQueryable<Product> query = dbContext.Products
            .AsNoTracking()
            .Where(product => !product.Deleted);
        
        if (category.HasValue)
        {
            query = query.Where(product => product.Category == category.Value);
        }

        return await query
            .OrderBy(product => product.ProductName)
            .ThenBy(product => product.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Count all active products
    /// </summary>
    public Task<int> CountAsync(ProductCategory? category = null, CancellationToken cancellationToken = default)
    {
        IQueryable<Product> query = dbContext.Products
            .AsNoTracking()
            .Where(product => !product.Deleted);
        
        if (category.HasValue)
        {
            query = query.Where(product => product.Category == category.Value);
        }

        return query.CountAsync(cancellationToken);
    }

    public async Task<Product> SaveAsync(Product product, CancellationToken cancellationToken = default)
    {
        await dbContext.Products.AddAsync(product, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public async Task RemoveAsync(Product product, CancellationToken cancellationToken = default)
    {
        product.Deleted = true;
        dbContext.Products.Update(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<Product> UpdateAsync(Product product, CancellationToken cancellationToken = default)
    {
        dbContext.Products.Update(product);
        await dbContext.SaveChangesAsync(cancellationToken);
        return product;
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return dbContext.Products
            .Include(product => product.DetailImages)
            .FirstOrDefaultAsync(
                product => product.Id == id && !product.Deleted,
                cancellationToken);
    }

    public async Task<ICollection<Product>> GetBySalespersonIdAsync(Guid salespersonId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Products
            .AsNoTracking()
            .Include(product => product.DetailImages)
            .Where(product => product.SalespersonId == salespersonId && !product.Deleted)
            .OrderByDescending(product => product.CreatedOn)
            .ThenBy(product => product.Id)
            .ToListAsync(cancellationToken);
    }
    private static readonly HashSet<string> IgnoredKeywords = ["para", "con", "del", "los", "las", "the", "and", "for"];

    /// <summary>
    /// Gets related products. Name keywords and category carry the same weight:
    /// a product matching both ranks above one matching only one of them.
    /// If fewer than <paramref name="count"/> products match, the rest are completed with other products.
    /// </summary>
    public async Task<ICollection<Product>> GetRelatedAsync(Product source, int count,
        CancellationToken cancellationToken = default)
    {
        if (count < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(count), "Count must be greater than 0");
        }

        var category = source.Category;
        var patterns = ExtractKeywords(source.ProductName)
            .Select(word => $"%{word}%")
            .ToArray();

        var candidates = dbContext.Products
            .AsNoTracking()
            .Where(product => !product.Deleted && product.Id != source.Id);

        var related = await candidates
            .Where(product => product.Category == category ||
                              patterns.Any(pattern => EF.Functions.ILike(product.ProductName, pattern)))
            .OrderByDescending(product =>
                (product.Category == category ? 1 : 0) +
                (patterns.Any(pattern => EF.Functions.ILike(product.ProductName, pattern)) ? 1 : 0))
            .ThenBy(product => product.ProductName)
            .ThenBy(product => product.Id)
            .Take(count)
            .ToListAsync(cancellationToken);

        if (related.Count >= count)
        {
            return related;
        }

        var excludedIds = related.Select(product => product.Id).ToList();
        var filler = await candidates
            .Where(product => !excludedIds.Contains(product.Id))
            .OrderByDescending(product => product.CreatedOn)
            .ThenBy(product => product.Id)
            .Take(count - related.Count)
            .ToListAsync(cancellationToken);

        return related.Concat(filler).ToList();
    }

    private static IEnumerable<string> ExtractKeywords(string productName)
    {
        return Regex.Split(productName.ToLowerInvariant(), @"[^\p{L}\p{N}]+")
            .Where(word => word.Length >= 3 && !IgnoredKeywords.Contains(word))
            .Distinct();
    }
}
