using qatu.domain.model;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.domain.model;

public class ProductSearchCriteriaTests
{
    [Fact]
    public void WithoutSorting_PreservesNameAscendingOrder()
    {
        var criteria = new ProductSearchCriteria(null, null, null, null, 1, 20);

        Assert.Equal(ProductSortField.Name, criteria.SortBy);
        Assert.Equal(SortDirection.Asc, criteria.SortDirection);
    }

    [Fact]
    public void WithoutOffset_UsesPageBasedPagination()
    {
        var criteria = new ProductSearchCriteria(null, null, null, null, 3, 5);

        Assert.Equal(10, criteria.Offset);
    }

    [Fact]
    public void WithNegativeOffset_RejectsOffset()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, null, null, 1, 20, offset: -1));

        Assert.Equal("offset", exception.ParamName);
    }

    [Theory]
    [InlineData("name", "asc", ProductSortField.Name, SortDirection.Asc)]
    [InlineData("price", "desc", ProductSortField.Price, SortDirection.Desc)]
    [InlineData("createdOn", "asc", ProductSortField.CreatedOn, SortDirection.Asc)]
    [InlineData(" PRICE ", " DESC ", ProductSortField.Price, SortDirection.Desc)]
    public void WithSupportedSorting_ResolvesFieldAndDirection(
        string field, string direction, ProductSortField expectedField, SortDirection expectedDirection)
    {
        var criteria = new ProductSearchCriteria(null, null, null, null, 1, 20, field, direction);

        Assert.Equal(expectedField, criteria.SortBy);
        Assert.Equal(expectedDirection, criteria.SortDirection);
    }

    [Theory]
    [InlineData("unknown", "asc", "sortBy")]
    [InlineData("", "asc", "sortBy")]
    [InlineData("1", "asc", "sortBy")]
    [InlineData("name", "unknown", "sortDirection")]
    [InlineData("name", "", "sortDirection")]
    [InlineData("name", "1", "sortDirection")]
    public void WithUnsupportedSorting_RejectsTheCorrespondingParameter(
        string field, string direction, string parameter)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new ProductSearchCriteria(null, null, null, null, 1, 20, field, direction));

        Assert.Equal(parameter, exception.ParamName);
    }
    [Fact]
    public void WithNegativeMinimumPrice_RejectsTheMinimum()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, -0.01m, null, 1, 20));

        Assert.Equal("minPrice", exception.ParamName);
    }

    [Fact]
    public void WithNegativeMaximumPrice_RejectsTheMaximum()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, null, -0.01m, 1, 20));

        Assert.Equal("maxPrice", exception.ParamName);
    }

    [Fact]
    public void WithMinimumAboveMaximum_RejectsThePriceRange()
    {
        Assert.Throws<ArgumentException>(() => new ProductSearchCriteria(null, null, 20m, 10m, 1, 20));
    }

    [Fact]
    public void WithEqualPriceLimits_PreservesAnExactPriceSearch()
    {
        var criteria = new ProductSearchCriteria(null, null, 0m, 0m, 1, 20);

        Assert.Equal(0m, criteria.MinPrice);
        Assert.Equal(0m, criteria.MaxPrice);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WithNonPositivePage_RejectsThePage(int page)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, null, null, page, 20));

        Assert.Equal("page", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void WithPageSizeOutsideAllowedLimits_RejectsTheSize(int pageSize)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, null, null, 1, pageSize));

        Assert.Equal("pageSize", exception.ParamName);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void WithPageSizeAtAllowedLimits_AcceptsTheSize(int pageSize)
    {
        var criteria = new ProductSearchCriteria(null, null, null, null, 1, pageSize);

        Assert.Equal(pageSize, criteria.PageSize);
    }

    [Fact]
    public void WithPageBeyondSupportedResultRange_RejectsBeforeIntegerOverflow()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ProductSearchCriteria(null, null, null, null, int.MaxValue, 100));

        Assert.Equal("page", exception.ParamName);
    }

    [Theory]
    [InlineData(" General ")]
    [InlineData("general")]
    public void WithSupportedCategory_NormalizesWhitespaceAndCase(string category)
    {
        var criteria = new ProductSearchCriteria(null, category, null, null, 1, 20);

        Assert.Equal(ProductCategory.General, criteria.Category);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("999")]
    public void WithUnsupportedCategory_RejectsTheCategory(string category)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new ProductSearchCriteria(null, category, null, null, 1, 20));

        Assert.Equal("category", exception.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void WithBlankSearchTerm_DoesNotApplyATextFilter(string? term)
    {
        Assert.Null(new ProductSearchCriteria(term, null, null, null, 1, 20).SearchTerm);
    }

    [Fact]
    public void WithSearchTerm_RemovesOnlySurroundingWhitespace()
    {
        var criteria = new ProductSearchCriteria("  green tea  ", null, null, null, 1, 20);

        Assert.Equal("green tea", criteria.SearchTerm);
    }

    [Fact]
    public void WithExplicitOffset_OverridesPageBasedOffset()
    {
        var criteria = new ProductSearchCriteria(null, null, null, null, 3, 20, offset: 7);

        Assert.Equal(7, criteria.Offset);
    }
}
