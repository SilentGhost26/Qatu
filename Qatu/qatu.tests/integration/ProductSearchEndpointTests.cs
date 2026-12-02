using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Xml.Linq;
using Microsoft.AspNetCore.OData;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using qatu.application.dto;
using qatu.application.service;
using qatu.domain.model;
using Qatu.Controllers;
using Qatu.Domain.Enums;
using Qatu.Querying;

namespace qatu.tests.integration;

public class ProductSearchEndpointTests : IAsyncLifetime
{
    private readonly Mock<IProductService> _service = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private ProductSearchCriteria? _criteria;

    public async Task InitializeAsync()
    {
        _service.Setup(service => service.SearchAsync(
                It.IsAny<ProductSearchCriteria>(), It.IsAny<CancellationToken>()))
            .Callback<ProductSearchCriteria, CancellationToken>((criteria, _) => _criteria = criteria)
            .ReturnsAsync(new PagedResponse<ProductCustomerResponseDto> { Items = [] });
        _service.Setup(service => service.GetByPaginationAsync(
                1, 10, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResponse<ProductCustomerResponseDto> { Items = [] });
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(_service.Object);
        builder.Services.AddControllers().AddApplicationPart(typeof(ProductController).Assembly)
            .AddApplicationPart(typeof(MetadataController).Assembly)
            .AddOData(CatalogODataConfiguration.Configure);
        builder.Services.AddOpenApi();
        _app = builder.Build();
        _app.MapControllers();
        _app.MapOpenApi();
        await _app.StartAsync();
        var address = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    [Fact]
    public async Task ODataCatalog_ReturnsFilteredCountAndExactOffset()
    {
        _service.Setup(service => service.QueryCatalog(null)).Returns(CreateCatalog());

        var body = await _client.GetFromJsonAsync<JsonElement>(
            "/odata/Products?$filter=Price%20ge%205&$orderby=Price%20desc&$skip=7&$top=2&$count=true");

        Assert.EndsWith("/odata/$metadata#Products", body.GetProperty("@odata.context").GetString());
        Assert.Equal(21, body.GetProperty("@odata.count").GetInt32());
        var items = body.GetProperty("value").EnumerateArray().ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal(18m, items[0].GetProperty("Price").GetDecimal());
        Assert.Equal(17m, items[1].GetProperty("Price").GetDecimal());
        Assert.False(body.TryGetProperty("@odata.nextLink", out _));
        Assert.False(body.TryGetProperty("items", out _));
    }

    [Theory]
    [InlineData("?$count=true", 5)]
    [InlineData("?$top=22&$count=true", 2)]
    public async Task ODataCatalog_NextLinkHonorsServerPageSizeAndRemainingTop(string query, int remaining)
    {
        _service.Setup(service => service.QueryCatalog(null)).Returns(CreateCatalog());

        var first = await _client.GetFromJsonAsync<JsonElement>("/odata/Products" + query);
        Assert.Equal(25, first.GetProperty("@odata.count").GetInt32());
        Assert.Equal(20, first.GetProperty("value").GetArrayLength());
        var next = await _client.GetFromJsonAsync<JsonElement>(first.GetProperty("@odata.nextLink").GetString());
        Assert.Equal(remaining, next.GetProperty("value").GetArrayLength());
        Assert.Equal(21m, next.GetProperty("value")[0].GetProperty("Price").GetDecimal());
        Assert.False(next.TryGetProperty("@odata.nextLink", out _));
    }

    [Fact]
    public async Task ODataCatalog_EmptyResultsOmitCountAndNextLinkUnlessRequested()
    {
        _service.Setup(service => service.QueryCatalog("tea")).Returns(Array.Empty<ProductCustomerResponseDto>().AsQueryable());

        var body = await _client.GetFromJsonAsync<JsonElement>("/odata/Products?searchTerm=tea");

        Assert.Empty(body.GetProperty("value").EnumerateArray());
        Assert.False(body.TryGetProperty("@odata.count", out _));
        Assert.False(body.TryGetProperty("@odata.nextLink", out _));
        _service.Verify(service => service.QueryCatalog("tea"), Times.Once);
    }

    [Theory]
    [InlineData("$top=101")]
    [InlineData("$skip=-1")]
    [InlineData("$orderby=CostPrice")]
    [InlineData("$filter=Unknown%20eq%201")]
    [InlineData("$select=ProductName")]
    [InlineData("$expand=Salesperson")]
    public async Task ODataCatalog_RejectsUnsupportedQueries(string query)
    {
        _service.Setup(service => service.QueryCatalog(null)).Returns(CreateCatalog());

        using var response = await _client.GetAsync("/odata/Products?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static IQueryable<ProductCustomerResponseDto> CreateCatalog()
    {
        return Enumerable.Range(1, 25).Select(index => new ProductCustomerResponseDto
        {
            Id = Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),
            ProductName = $"Product {index:D2}",
            ProductCode = $"PROD-{index:D2}",
            Description = $"Product {index:D2}",
            Price = index,
            Category = ProductCategory.General,
            SalespersonId = Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),

        }).AsQueryable().OrderBy(product => product.ProductName).ThenBy(product => product.Id);
    }

    [Fact]
    public async Task CatalogMetadata_DescribesProductKeyAndCatalogProperties()
    {
        using var response = await _client.GetAsync("/odata/$metadata");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = XDocument.Parse(await response.Content.ReadAsStringAsync());
        XNamespace edm = "http://docs.oasis-open.org/odata/ns/edm";
        var products = Assert.Single(document.Descendants(edm + "EntitySet"),
            element => (string?)element.Attribute("Name") == "Products");
        Assert.Equal("Qatu.Catalog.Product", (string?)products.Attribute("EntityType"));
        var product = Assert.Single(document.Descendants(edm + "EntityType"),
            element => (string?)element.Attribute("Name") == "Product");
        Assert.Equal("Id", (string?)product.Element(edm + "Key")?
            .Element(edm + "PropertyRef")?.Attribute("Name"));
        Assert.Contains(product.Elements(edm + "Property"),
            property => (string?)property.Attribute("Name") == "Price" &&
                        (string?)property.Attribute("Type") == "Edm.Decimal");
        Assert.Contains(product.Elements(edm + "Property"),
            property => (string?)property.Attribute("Name") == "ProductName");
    }

    [Theory]
    [InlineData("", ProductSortField.Name, SortDirection.Asc)]
    [InlineData("?sortBy=price&sortDirection=desc", ProductSortField.Price, SortDirection.Desc)]
    [InlineData("?sortBy=createdOn&sortDirection=asc", ProductSortField.CreatedOn, SortDirection.Asc)]
    public async Task Search_PassesRequestedSortingToService(
        string query, ProductSortField field, SortDirection direction)
    {
        using var response = await _client.GetAsync("/api/v1/products/search" + query);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(_criteria);
        Assert.Equal(field, _criteria.SortBy);
        Assert.Equal(direction, _criteria.SortDirection);
    }

    [Theory]
    [InlineData("sortBy", "unsupported")]
    [InlineData("sortDirection", "unsupported")]
    public async Task Search_WithUnsupportedSorting_ReturnsValidationProblem(string parameter, string value)
    {
        using var response = await _client.GetAsync($"/api/v1/products/search?{parameter}={value}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(parameter, out _));
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("$filter=Price%20ge%2010")]
    [InlineData("$orderby=Price%20desc")]
    [InlineData("$top=5&$skip=7")]
    [InlineData("$count=true")]
    [InlineData("$unknown=true")]
    [InlineData("$top=5&page=2")]
    [InlineData("searchTerm=tea&$filter=Price%20ge%2010&minPrice=5")]
    public async Task Search_WithODataOptions_DirectsClientToOfficialEndpointWithoutCallingService(string query)
    {
        using var response = await _client.GetAsync("/api/v1/products/search?" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("/odata/Products", body.GetProperty("errors").GetProperty("$query")[0].GetString());
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Search_WithLegacyFilters_PreservesCriteriaAndPagedResponse()
    {
        using var response = await _client.GetAsync(
            "/api/v1/products/search?searchTerm=tea&category=General&minPrice=10&maxPrice=100&page=2&pageSize=5&sortBy=price&sortDirection=desc");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(_criteria);
        Assert.Equal("tea", _criteria.SearchTerm);
        Assert.Equal(ProductCategory.General, _criteria.Category);
        Assert.Equal(10m, _criteria.MinPrice);
        Assert.Equal(100m, _criteria.MaxPrice);
        Assert.Equal(2, _criteria.Page);
        Assert.Equal(5, _criteria.PageSize);
        Assert.Equal(ProductSortField.Price, _criteria.SortBy);
        Assert.Equal(SortDirection.Desc, _criteria.SortDirection);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.TryGetProperty("items", out _));
        Assert.False(body.TryGetProperty("value", out _));
    }

    [Fact]
    public async Task Catalog_WithoutSearchParameters_KeepsExistingPagination()
    {
        using var response = await _client.GetAsync("/api/v1/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _service.Verify(service => service.GetByPaginationAsync(1, 10, null,
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Null(_criteria);
    }

    [Fact]
    public async Task OpenApi_DescribesSortValuesAndDefaults()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var parameters = document.GetProperty("paths").GetProperty("/api/v1/products/search")
            .GetProperty("get").GetProperty("parameters").EnumerateArray().ToArray();
        var field = Assert.Single(parameters, parameter => parameter.GetProperty("name").GetString() == "sortBy");
        var direction = Assert.Single(parameters, parameter => parameter.GetProperty("name").GetString() == "sortDirection");

        Assert.Contains("createdOn", field.GetProperty("description").GetString());
        Assert.Contains("price", field.GetProperty("description").GetString());
        Assert.Contains("desc", direction.GetProperty("description").GetString());
        Assert.Equal("name", field.GetProperty("schema").GetProperty("default").GetString());
        Assert.Equal("asc", direction.GetProperty("schema").GetProperty("default").GetString());
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }
}
