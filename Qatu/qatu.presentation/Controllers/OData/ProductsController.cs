using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OData.Query;
using Microsoft.AspNetCore.OData.Routing.Controllers;
using qatu.application.dto;
using qatu.application.service;

namespace Qatu.Controllers.OData;

/// <summary>Exposes the customer product catalog through the OData protocol.</summary>
/// <param name="productService">The service that supplies the deferred catalog query.</param>
public class ProductsController(IProductService productService) : ODataController
{
    /// <summary>Searches the catalog using validated OData filters, ordering, and pagination.</summary>
    /// <param name="searchTerm">The optional product name or code to match.</param>
    /// <returns>The catalog query, serialized and paged by OData.</returns>
    [EndpointSummary("Query the product catalog with OData")]
    [EndpointDescription("Supports $filter, $orderby (ProductName, Price, CreatedOn), $skip, $top (0-100), and $count=true. The server returns pages of 20 products. $top limits the total requested results across pages. Responses contain value and @odata.context, with @odata.count when requested and @odata.nextLink when more results remain. searchTerm matches the product name or code. Metadata is available at /odata/$metadata.")]
    [EnableQuery(PageSize = 20, MaxTop = 100, MaxNodeCount = 32,
        AllowedOrderByProperties = "ProductName,Price,CreatedOn",
        AllowedQueryOptions = AllowedQueryOptions.Filter | AllowedQueryOptions.OrderBy |
                              AllowedQueryOptions.Top | AllowedQueryOptions.Skip | AllowedQueryOptions.Count)]
    public IQueryable<ProductCustomerResponseDto> Get([FromQuery] string? searchTerm = null)
    {
        return productService.QueryCatalog(searchTerm);
    }
}
