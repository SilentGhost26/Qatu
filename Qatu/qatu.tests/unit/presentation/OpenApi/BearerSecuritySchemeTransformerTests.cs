using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Moq;
using Qatu.OpenApi;

namespace qatu.tests.unit.presentation.OpenApi;

public class BearerSecuritySchemeTransformerTests
{
    private readonly Mock<IAuthenticationSchemeProvider> _schemes = new();
    private readonly OpenApiDocumentTransformerContext _context = new()
    {
        DocumentName = "v1", DescriptionGroups = [], ApplicationServices = Mock.Of<IServiceProvider>()
    };

    [Fact]
    public async Task TransformAsync_WithBearerAuthentication_DescribesJwtHeaderAndSecuresOperations()
    {
        _schemes.Setup(provider => provider.GetAllSchemesAsync()).ReturnsAsync(
            [new AuthenticationScheme("Bearer", "Bearer", typeof(JwtBearerHandler))]);
        var document = CreateDocument();

        await new BearerSecuritySchemeTransformer(_schemes.Object).TransformAsync(document, _context, CancellationToken.None);

        var scheme = Assert.IsType<OpenApiSecurityScheme>(document.Components!.SecuritySchemes!["Bearer"]);
        Assert.Equal(SecuritySchemeType.Http, scheme.Type);
        Assert.Equal("bearer", scheme.Scheme);
        Assert.Equal(ParameterLocation.Header, scheme.In);
        Assert.Equal("JWT", scheme.BearerFormat);
        foreach (var operation in document.Paths!.Values.SelectMany(item => item.Operations!.Values))
        {
            var requirement = Assert.Single(operation.Security!);
            var reference = Assert.IsType<OpenApiSecuritySchemeReference>(Assert.Single(requirement.Keys));
            Assert.Equal("Bearer", reference.Reference.Id);
        }
    }

    [Fact]
    public async Task TransformAsync_WithoutBearerAuthentication_DoesNotAddASecurityRequirement()
    {
        _schemes.Setup(provider => provider.GetAllSchemesAsync()).ReturnsAsync([]);
        var document = CreateDocument();

        await new BearerSecuritySchemeTransformer(_schemes.Object).TransformAsync(document, _context, CancellationToken.None);

        Assert.Null(document.Components);
        Assert.All(document.Paths!.Values.SelectMany(item => item.Operations!.Values), operation => Assert.Null(operation.Security));
    }

    [Fact]
    public async Task TransformAsync_WithExistingOperationRequirements_PreservesThemWhenAddingBearer()
    {
        _schemes.Setup(provider => provider.GetAllSchemesAsync()).ReturnsAsync(
            [new AuthenticationScheme("Bearer", "Bearer", typeof(JwtBearerHandler))]);
        var document = CreateDocument();
        document.Components = new OpenApiComponents();
        var components = document.Components;
        var existing = new OpenApiSecurityRequirement();
        var operation = document.Paths!["/products"].Operations![HttpMethod.Get];
        operation.Security = [existing];

        await new BearerSecuritySchemeTransformer(_schemes.Object).TransformAsync(document, _context, CancellationToken.None);

        Assert.Same(components, document.Components);
        Assert.Contains(existing, operation.Security);
        Assert.Equal(2, operation.Security.Count);
    }

    private static OpenApiDocument CreateDocument()
    {
        return new OpenApiDocument
        {
            Paths = new OpenApiPaths
            {
                ["/products"] = new OpenApiPathItem
                {
                    Operations = new Dictionary<HttpMethod, OpenApiOperation>
                    {
                        [HttpMethod.Get] = new(), [HttpMethod.Post] = new()
                    }
                }
            }
        };
    }
}
