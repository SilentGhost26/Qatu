using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class ProductRepositoryImplTests
{
    private static readonly MethodInfo ExtractKeywordsMethod = typeof(ProductRepositoryImpl)
        .GetMethod("ExtractKeywords", BindingFlags.Static | BindingFlags.NonPublic)!;

    private static readonly ProductCategory OtherCategory = Enum.GetValues<ProductCategory>()
        .First(category => category != ProductCategory.General);

    private readonly string _databaseName = Guid.NewGuid().ToString();

    private QatuDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<QatuDbContext>()
            .UseInMemoryDatabase(_databaseName)
            .Options);

    [Fact]
    public async Task QueryCatalog_WithoutSearchTerm_ReturnsOnlyActiveProducts()
    {
        var active = await SeedProductAsync("Active");
        await SeedProductAsync("Deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new ProductRepositoryImpl(context);

        var withNull = await repository.QueryCatalog(null).ToListAsync();
        var withBlank = await repository.QueryCatalog("   ").ToListAsync();

        Assert.Equal(active.Id, Assert.Single(withNull).Id);
        Assert.Equal(active.Id, Assert.Single(withBlank).Id);
    }

    [Fact]
    public async Task SaveAsync_PersistsProductAndReturnsIt()
    {
        var product = NewProduct("Saved");
        await using (var context = CreateContext())
        {
            var result = await new ProductRepositoryImpl(context).SaveAsync(product);

            Assert.Same(product, result);
        }

        await using var verify = CreateContext();
        var stored = await verify.Products.SingleAsync();
        Assert.Equal("Saved", stored.ProductName);
        Assert.NotEqual(default, stored.CreatedOn);
    }

    [Fact]
    public async Task UpdateAsync_PersistsChangesAndReturnsProduct()
    {
        var product = await SeedProductAsync("Old name");
        product.ProductName = "New name";
        product.InStock = 3;
        await using (var context = CreateContext())
        {
            var result = await new ProductRepositoryImpl(context).UpdateAsync(product);

            Assert.Equal("New name", result.ProductName);
        }

        await using var verify = CreateContext();
        var stored = await verify.Products.SingleAsync();
        Assert.Equal("New name", stored.ProductName);
        Assert.Equal(3, stored.InStock);
    }

    [Fact]
    public async Task RemoveAsync_SoftDeletesProductInsteadOfDeletingIt()
    {
        var product = await SeedProductAsync("To remove");
        await using (var context = CreateContext())
        {
            await new ProductRepositoryImpl(context).RemoveAsync(product);
        }

        await using var verify = CreateContext();
        Assert.True((await verify.Products.SingleAsync()).Deleted);
        Assert.Null(await new ProductRepositoryImpl(verify).GetByIdAsync(product.Id));
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductIsActive_ReturnsProductWithDetailImages()
    {
        var product = await SeedProductAsync("Found");
        await using var context = CreateContext();

        var result = await new ProductRepositoryImpl(context).GetByIdAsync(product.Id);

        Assert.NotNull(result);
        Assert.Equal(product.Id, result.Id);
        Assert.NotNull(result.DetailImages);
    }

    [Fact]
    public async Task GetByIdAsync_WhenProductIsSoftDeletedOrUnknown_ReturnsNull()
    {
        var deleted = await SeedProductAsync("Deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new ProductRepositoryImpl(context);

        Assert.Null(await repository.GetByIdAsync(deleted.Id));
        Assert.Null(await repository.GetByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetBySalespersonIdAsync_ReturnsActiveProductsOfThatSalespersonNewestFirst()
    {
        var salespersonId = Guid.NewGuid();
        var older = await SeedProductAsync("Older", salespersonId: salespersonId);
        await Task.Delay(20);
        var newer = await SeedProductAsync("Newer", salespersonId: salespersonId);
        await SeedProductAsync("Deleted", deleted: true, salespersonId: salespersonId);
        await SeedProductAsync("Other seller", salespersonId: Guid.NewGuid());
        await using var context = CreateContext();

        var result = await new ProductRepositoryImpl(context).GetBySalespersonIdAsync(salespersonId);

        Assert.Equal(new[] { newer.Id, older.Id }, result.Select(product => product.Id));
    }

    [Fact]
    public async Task GetBySalespersonIdAsync_WhenSalespersonHasNoProducts_ReturnsEmpty()
    {
        await SeedProductAsync("Someone else's");
        await using var context = CreateContext();

        Assert.Empty(await new ProductRepositoryImpl(context).GetBySalespersonIdAsync(Guid.NewGuid()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetByPagination_WhenPageNumberIsInvalid_ThrowsArgumentOutOfRange(int pageNumber)
    {
        await using var context = CreateContext();

        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new ProductRepositoryImpl(context).GetByPagination(pageNumber, 10));

        Assert.Equal("pageNumber", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task GetByPagination_WhenPageSizeIsInvalid_ThrowsArgumentOutOfRange(int pageSize)
    {
        await using var context = CreateContext();

        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new ProductRepositoryImpl(context).GetByPagination(1, pageSize));

        Assert.Equal("pageSize", exception.ParamName);
    }

    [Fact]
    public async Task GetByPagination_OrdersByNameAndSplitsIntoPages()
    {
        await SeedProductAsync("Charlie");
        await SeedProductAsync("Alpha");
        await SeedProductAsync("Bravo");
        await using var context = CreateContext();
        var repository = new ProductRepositoryImpl(context);

        var firstPage = await repository.GetByPagination(1, 2);
        var secondPage = await repository.GetByPagination(2, 2);

        Assert.Equal(new[] { "Alpha", "Bravo" }, firstPage.Select(product => product.ProductName));
        Assert.Equal("Charlie", Assert.Single(secondPage).ProductName);
    }

    [Fact]
    public async Task GetByPagination_FiltersByCategoryAndExcludesDeleted()
    {
        await SeedProductAsync("General product");
        var expected = await SeedProductAsync("Categorized", category: OtherCategory);
        await SeedProductAsync("Deleted categorized", category: OtherCategory, deleted: true);
        await using var context = CreateContext();

        var result = await new ProductRepositoryImpl(context).GetByPagination(1, 10, OtherCategory);

        Assert.Equal(expected.Id, Assert.Single(result).Id);
    }

    [Fact]
    public async Task CountAsync_CountsOnlyActiveProducts()
    {
        await SeedProductAsync("One");
        await SeedProductAsync("Two", category: OtherCategory);
        await SeedProductAsync("Deleted", deleted: true);
        await using var context = CreateContext();
        var repository = new ProductRepositoryImpl(context);

        Assert.Equal(2, await repository.CountAsync());
        Assert.Equal(1, await repository.CountAsync(OtherCategory));
    }

    [Fact]
    public async Task CountAsync_WhenNoProductMatchesCategory_ReturnsZero()
    {
        await SeedProductAsync("General product");
        await using var context = CreateContext();

        Assert.Equal(0, await new ProductRepositoryImpl(context).CountAsync(OtherCategory));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task GetRelatedAsync_WhenCountIsInvalid_ThrowsArgumentOutOfRange(int count)
    {
        await using var context = CreateContext();

        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            new ProductRepositoryImpl(context).GetRelatedAsync(NewProduct("Source"), count));

        Assert.Equal("count", exception.ParamName);
    }

    [Fact]
    public void ExtractKeywords_LowercasesSplitsOnSymbolsAndDropsShortAndIgnoredWords()
    {
        Assert.Equal(
            new[] { "audífonos", "sony", "1000xm4", "gaming" },
            ExtractKeywords("Audífonos Sony WH-1000XM4 para gaming"));
    }

    [Fact]
    public void ExtractKeywords_RemovesDuplicates()
    {
        Assert.Equal(new[] { "mouse" }, ExtractKeywords("Mouse mouse MOUSE"));
    }

    [Fact]
    public void ExtractKeywords_DropsWordsShorterThanThreeCharactersAndIgnoredKeywords()
    {
        Assert.Equal(new[] { "usb" }, ExtractKeywords("The TV and USB for PC"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("!! ?? ab")]
    [InlineData("para con del los las the and for")]
    public void ExtractKeywords_WithoutValidWords_ReturnsEmpty(string name)
    {
        Assert.Empty(ExtractKeywords(name));
    }

    private static List<string> ExtractKeywords(string name) =>
        ((IEnumerable<string>)ExtractKeywordsMethod.Invoke(null, new object[] { name })!).ToList();

    private async Task<Product> SeedProductAsync(
        string name,
        ProductCategory category = ProductCategory.General,
        bool deleted = false,
        Guid? salespersonId = null)
    {
        await using var context = CreateContext();
        var product = NewProduct(name);
        product.Category = category;
        product.Deleted = deleted;
        if (salespersonId.HasValue)
            product.SalespersonId = salespersonId.Value;
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product;
    }

    private static Product NewProduct(string name) => new()
    {
        Id = Guid.NewGuid(),
        ProductCode = Guid.NewGuid().ToString(),
        ProductName = name,
        CostPrice = 10m,
        MarkupPercentage = 25m,
        InStock = 10,
        Description = "description test"
    };
}