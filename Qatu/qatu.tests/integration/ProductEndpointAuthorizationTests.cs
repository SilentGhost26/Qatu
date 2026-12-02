using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using Qatu.Domain.Enums;
using qatu.application.service;
using Qatu.Controllers;

namespace qatu.tests.integration;

public class ProductEndpointAuthorizationTests : IAsyncLifetime
{
    private const string SigningKey = "product-endpoint-tests-signing-key-0123456789";
    private readonly Mock<IProductService> _service = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(_service.Object);
        builder.Services.AddControllers().AddApplicationPart(typeof(ProductController).Assembly);
        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "product-tests",
                    ValidateAudience = true,
                    ValidAudience = "product-tests",
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                    RoleClaimType = "role"
                };
            });
        builder.Services.AddAuthorization();

        _app = builder.Build();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapControllers();
        await _app.StartAsync();

        var address = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        _client = new HttpClient { BaseAddress = new Uri(address) };
    }

    [Theory]
    [InlineData("GET", "/api/v1/products/mine")]
    [InlineData("GET", "/api/v1/products/mine/11111111-1111-1111-1111-111111111111")]
    [InlineData("POST", "/api/v1/products")]
    [InlineData("PUT", "/api/v1/products/11111111-1111-1111-1111-111111111111")]
    [InlineData("DELETE", "/api/v1/products/11111111-1111-1111-1111-111111111111")]
    public async Task ProductManagementEndpoints_WithCustomerRole_ReturnForbiddenWithoutCallingService(
        string method,
        string endpoint)
    {
        Authenticate(role: "Customer");
        using var request = new HttpRequestMessage(new HttpMethod(method), endpoint);

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("GET", "/api/v1/products/mine")]
    [InlineData("GET", "/api/v1/products/mine/11111111-1111-1111-1111-111111111111")]
    [InlineData("POST", "/api/v1/products")]
    [InlineData("PUT", "/api/v1/products/11111111-1111-1111-1111-111111111111")]
    [InlineData("DELETE", "/api/v1/products/11111111-1111-1111-1111-111111111111")]
    public async Task ProductManagementEndpoints_WithoutAuthentication_ReturnUnauthorizedWithoutCallingService(
        string method, string endpoint)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), endpoint);

        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("PUT", true)]
    [InlineData("DELETE", true)]
    [InlineData("PUT", false)]
    [InlineData("DELETE", false)]
    public async Task ProductMutations_DistinguishForbiddenFromMissingProducts(string method, bool forbidden)
    {
        var productId = Guid.NewGuid();
        const string firebaseUid = "salesperson-uid";
        Exception error = forbidden
            ? new ForbiddenException("You do not have permission to manage this product.")
            : new NotFoundException("product not found");
        _service.Setup(service => service.UpdateProductAsync(
            It.IsAny<UpdateProductDto>(), firebaseUid, productId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(error);
        _service.Setup(service => service.RemoveProductByIdAsync(
            productId, firebaseUid, It.IsAny<CancellationToken>())).ThrowsAsync(error);
        Authenticate(firebaseUid, "Salesperson");
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/api/v1/products/{productId}");
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new UpdateProductDto
            {
                ProductName = "Updated product", Category = ProductCategory.General,
                CostPrice = 80m, MarkupPercentage = 25m, Stock = 5, Description = "Description"
            });
        }

        using var response = await _client.SendAsync(request);

        Assert.Equal(forbidden ? HttpStatusCode.Forbidden : HttpStatusCode.NotFound, response.StatusCode);
        if (method == "PUT")
            _service.Verify(service => service.UpdateProductAsync(
                It.IsAny<UpdateProductDto>(), firebaseUid, productId, It.IsAny<CancellationToken>()), Times.Once);
        else
            _service.Verify(service => service.RemoveProductByIdAsync(
                productId, firebaseUid, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetOwnProducts_WithSalespersonRole_ReachesProductService()
    {
        const string firebaseUid = "salesperson-uid";
        _service
            .Setup(service => service.GetByFirebaseIdAsync(
                firebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ProductResponseDto>());
        Authenticate(firebaseUid, "Salesperson");

        using var response = await _client.GetAsync("/api/v1/products/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _service.Verify(service => service.GetByFirebaseIdAsync(
            firebaseUid, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetOwnedProduct_UsesTokenIdentityAndIgnoresClientSuppliedIdentity()
    {
        var productId = Guid.NewGuid();
        const string firebaseUid = "owner-uid";
        _service.Setup(service => service.GetOwnedByIdAsync(
            productId, firebaseUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductResponseDto
            {
                Id = productId, ProductCode = "OWNED-001", ProductName = "Owned product",
                Description = "Description", SalespersonId = Guid.NewGuid()
            });
        Authenticate(firebaseUid, "Salesperson");

        using var response = await _client.GetAsync($"/api/v1/products/mine/{productId}?firebaseId=another-user");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(productId, (await response.Content.ReadFromJsonAsync<ProductResponseDto>())!.Id);
        _service.Verify(service => service.GetOwnedByIdAsync(
            productId, firebaseUid, It.IsAny<CancellationToken>()), Times.Once);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetOwnedProduct_WithoutFirebaseUid_ReturnsUnauthorizedWithoutCallingService()
    {
        Authenticate("", "Salesperson");

        using var response = await _client.GetAsync($"/api/v1/products/mine/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(500)]
    public async Task GetOwnedProduct_DistinguishesAccessDenialNotFoundAndUnexpectedFailure(int status)
    {
        var productId = Guid.NewGuid();
        Exception error = status switch
        {
            403 => new ForbiddenException("Access denied"),
            404 => new NotFoundException("product not found"),
            _ => new InvalidOperationException("private database details")
        };
        _service.Setup(service => service.GetOwnedByIdAsync(
            productId, "requester-uid", It.IsAny<CancellationToken>())).ThrowsAsync(error);
        Authenticate("requester-uid", "Salesperson");

        using var response = await _client.GetAsync($"/api/v1/products/mine/{productId}");

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.DoesNotContain("private database details", await response.Content.ReadAsStringAsync());
        _service.Verify(service => service.GetOwnedByIdAsync(
            productId, "requester-uid", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublicProductDetail_WithoutAuthentication_RemainsAccessible()
    {
        var productId = Guid.NewGuid();
        _service.Setup(service => service.GetByIdAsync(productId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ProductResponseDto
            {
                Id = productId, ProductCode = "PUBLIC-001", ProductName = "Public product",
                Description = "Description", SalespersonId = Guid.NewGuid()
            });

        using var response = await _client.GetAsync($"/api/v1/products/{productId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        _service.Verify(service => service.GetByIdAsync(productId, It.IsAny<CancellationToken>()), Times.Once);
        _service.VerifyNoOtherCalls();
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }

    private void Authenticate(string uid = "customer-uid", string role = "Customer")
    {
        var token = new JwtSecurityToken(
            issuer: "product-tests",
            audience: "product-tests",
            claims: [new Claim("user_id", uid), new Claim("role", role)],
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                SecurityAlgorithms.HmacSha256));
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            new JwtSecurityTokenHandler().WriteToken(token));
    }
}
