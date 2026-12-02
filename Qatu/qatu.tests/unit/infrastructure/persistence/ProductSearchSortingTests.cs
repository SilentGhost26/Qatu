using System.Data;
using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OData;
using Microsoft.AspNetCore.OData.Query;
using qatu.application.dto;
using qatu.application.mapper;
using qatu.application.service.impl;
using Qatu.Querying;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Moq;
using qatu.domain.model;
using qatu.domain.repository;
using qatu.application.service;
using Qatu.Infrastructure.Persistence;
using qatu.infrastructure.persistence.postgres.impl;

namespace qatu.tests.unit.infrastructure.persistence;

public class ProductSearchSortingTests
{
    [Fact]
    public void ODataCatalog_TranslatesProjectedPriceAndFilteringBeforeExactOffset()
    {
        using var context = new QatuDbContext(new DbContextOptionsBuilder<QatuDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused").Options);
        var service = new ProductServiceImpl(
            new ProductRepositoryImpl(context),
            Mock.Of<IImageService>(),
            Mock.Of<ISalespersonRepository>(),
            new ProductMapper(new ImageMapper()));
        var options = new ODataOptions();
        CatalogODataConfiguration.Configure(options);
        var request = new DefaultHttpContext().Request;
        request.QueryString = new QueryString("?$filter=Price%20ge%2010&$orderby=Price%20desc&$skip=7&$top=2");
        var queryOptions = new ODataQueryOptions<ProductCustomerResponseDto>(
            new ODataQueryContext(options.RouteComponents["odata"].EdmModel, typeof(ProductCustomerResponseDto), null), request);

        var query = (IQueryable<ProductCustomerResponseDto>)queryOptions.ApplyTo(service.QueryCatalog(" tea "),
            new ODataQuerySettings { HandleNullPropagation = HandleNullPropagationOption.False });
        var sql = query.ToQueryString();

        Assert.Contains("ILIKE", sql);
        Assert.Contains("%tea%", sql);
        Assert.Contains("round(", sql);
        Assert.Contains("\"Deleted\"", sql);
        Assert.Contains("DESC", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Matches(@"(?m)^-- @\w+='7'(\s|$)|OFFSET 7", sql);
        Assert.True(sql.IndexOf("WHERE", StringComparison.Ordinal) < sql.IndexOf("ORDER BY", StringComparison.Ordinal));
        Assert.True(sql.IndexOf("ORDER BY", StringComparison.Ordinal) < sql.IndexOf("LIMIT", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, null, "ProductName", false)]
    [InlineData("name", "asc", "ProductName", false)]
    [InlineData("name", "desc", "ProductName", true)]
    [InlineData("price", "asc", "CostPrice", false)]
    [InlineData("price", "desc", "CostPrice", true)]
    [InlineData("createdOn", "asc", "CreatedOn", false)]
    [InlineData("createdOn", "desc", "CreatedOn", true)]
    [InlineData("price", "asc", "CostPrice", false, 7)]
    public async Task SearchAsync_TranslatesSortingAndFiltersBeforePagination(
        string? field, string? direction, string column, bool descending, int? offset = null)
    {
        var capture = new QueryCapture();
        using var context = new QatuDbContext(new DbContextOptionsBuilder<QatuDbContext>()
            .UseNpgsql("Host=localhost;Database=unused;Username=unused;Password=unused")
            .AddInterceptors(new SkipConnection(), capture)
            .Options);
        var repository = new ProductRepositoryImpl(context);
        var criteria = new ProductSearchCriteria("console", "General", 10m, 100m, 2, 5, field, direction, offset);

        await Assert.ThrowsAsync<QueryCapturedException>(() => repository.SearchAsync(criteria));

        var sql = capture.Sql;
        var ordering = Regex.Match(sql, @"ORDER BY ([^
]+)").Groups[1].Value;
        Assert.Contains($"\"{column}\"", ordering);
        Assert.Equal(descending, ordering.Contains(" DESC"));
        Assert.Matches(@", \w+\.""Id""$", ordering);
        Assert.Contains("ILIKE", sql);
        Assert.Contains("\"Deleted\"", sql);
        Assert.Contains("\"Category\"", sql);
        Assert.Contains("\"MarkupPercentage\"", sql);
        Assert.True(sql.IndexOf("WHERE", StringComparison.Ordinal) < sql.IndexOf("ORDER BY", StringComparison.Ordinal));
        Assert.True(sql.IndexOf("ORDER BY", StringComparison.Ordinal) < sql.IndexOf("LIMIT", StringComparison.Ordinal));
        Assert.Contains("OFFSET", sql);
        Assert.Equal(offset ?? 5, capture.Offset);
    }

    private sealed class QueryCapturedException : Exception;

    private sealed class SkipConnection : DbConnectionInterceptor
    {
        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result,
            CancellationToken cancellationToken = default)
        {
            return ValueTask.FromResult(InterceptionResult.Suppress());
        }
    }

    private sealed class QueryCapture : DbCommandInterceptor
    {
        public string Sql { get; private set; } = string.Empty;
        public int Offset { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("count(*)", StringComparison.OrdinalIgnoreCase))
            {
                var count = new DataTable();
                count.Columns.Add("count", typeof(int));
                count.Rows.Add(0);
                return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(count.CreateDataReader()));
            }

            Sql = command.CommandText;
            var parameterName = Regex.Match(Sql, @"OFFSET @(\w+)").Groups[1].Value;
            Offset = (int)command.Parameters[parameterName].Value!;
            throw new QueryCapturedException();
        }
    }
}
