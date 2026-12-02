using Microsoft.AspNetCore.OData;
using Microsoft.OData.ModelBuilder;
using qatu.application.dto;

namespace Qatu.Querying;

/// <summary>Configures the OData routes and public model for the product catalog.</summary>
public static class CatalogODataConfiguration
{
    /// <summary>Registers catalog metadata and enables supported query capabilities.</summary>
    /// <param name="options">The OData options to configure.</param>
    public static void Configure(ODataOptions options)
    {
        var builder = new ODataConventionModelBuilder
        {
            Namespace = "Qatu.Catalog",
            ContainerName = "Container"
        };
        builder.EntitySet<ProductCustomerResponseDto>("Products");
        builder.EntityType<ProductCustomerResponseDto>().Name = "Product";

        options.Filter().OrderBy().Count().SetMaxTop(100)
            .AddRouteComponents("odata", builder.GetEdmModel());
    }
}
