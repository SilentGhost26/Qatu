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
using qatu.application.mapper;
using qatu.application.service;
using qatu.application.service.impl;
using Qatu.Controllers;
using Qatu.Domain.Entities;
using qatu.domain.repository;

namespace qatu.tests.integration;

public class CartEndpointTests : IAsyncLifetime
{
    private const string SigningKey = "cart-endpoint-tests-signing-key-0123456789";
    private const string OwnerUid = "cart-owner";
    private readonly Mock<ICartRepository> _repository = new();
    private readonly Cart _cart = new() { Id = Guid.NewGuid() };
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private string Endpoint => $"/api/v1/carts/{_cart.Id}/items/{_cart.Items.Single().ProductId}/quantity";

    public async Task InitializeAsync()
    {
        var product = new Product
        {
            Id = Guid.NewGuid(), ProductCode = "TEST-001", ProductName = "Test product",
            CostPrice = 10m, MarkupPercentage = 25m, InStock = 5,
            Description = "description test"
        };
        _cart.Items.Add(new CartItem
        {
            Id = Guid.NewGuid(), CartId = _cart.Id, ProductId = product.Id,
            Product = product, Quantity = 1
        });
        _repository.Setup(repository => repository.GetByOwnerAsync(
                It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid id, string uid, CancellationToken _) =>
                id == _cart.Id && uid == OwnerUid ? _cart : null);
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton(_repository.Object);
        builder.Services.AddScoped<CartMapper>();
        builder.Services.AddScoped<ICartService, CartServiceImpl>();
        builder.Services.AddControllers().AddApplicationPart(typeof(CartController).Assembly);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = "cart-tests",
                ValidateAudience = true, ValidAudience = "cart-tests",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
                ValidateLifetime = true, ClockSkew = TimeSpan.Zero, RoleClaimType = "role"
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

    [Fact]
    public async Task UpdateQuantity_WithCustomerToken_ReturnsRecalculatedCartAndSaves()
    {
        Authenticate();

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 3 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<CartResponseDto>();
        Assert.NotNull(cart);
        Assert.Equal(_cart.Id, cart.Id);
        Assert.Equal(37.50m, cart.Total);
        Assert.Equal(3, Assert.Single(cart.Items).Quantity);
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("missing", HttpStatusCode.Unauthorized)]
    [InlineData("invalid", HttpStatusCode.Unauthorized)]
    [InlineData("expired", HttpStatusCode.Unauthorized)]
    [InlineData("Admin", HttpStatusCode.Forbidden)]
    [InlineData("Salesperson", HttpStatusCode.Forbidden)]
    public async Task UpdateQuantity_WithoutValidCustomerToken_DoesNotReachRepository(
        string tokenType, HttpStatusCode expected)
    {
        if (tokenType == "invalid")
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "invalid-token");
        else if (tokenType == "expired")
            Authenticate(expires: DateTime.UtcNow.AddMinutes(-1));
        else if (tokenType != "missing")
            Authenticate(role: tokenType);

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 3 });

        Assert.Equal(expected, response.StatusCode);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("{\"quantity\":0}")]
    [InlineData("{\"quantity\":-1}")]
    [InlineData("{\"quantity\":1.5}")]
    [InlineData("{\"quantity\":null}")]
    [InlineData("{\"quantity\":\"invalid\"}")]
    public async Task UpdateQuantity_WithInvalidBody_ReturnsBadRequestBeforeQueryingCart(string json)
    {
        Authenticate();
        using var body = new StringContent(json, Encoding.UTF8, "application/json");

        using var response = await _client.PatchAsync(Endpoint, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdateQuantity_WithAnotherCustomersToken_ReturnsNotFoundWithoutSaving()
    {
        Authenticate(uid: "another-customer");

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 3 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(1, _cart.Items.Single().Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantity_AboveStock_ReturnsBadRequestWithoutSaving()
    {
        Authenticate();

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 6 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, _cart.Items.Single().Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantity_WhenCartIsConfirmed_ReturnsConflictWithoutSaving()
    {
        Authenticate();
        _cart.Order = new QatuOrder { CartId = _cart.Id };

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 3 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(1, _cart.Items.Single().Quantity);
        VerifyNotSaved();
    }

    [Fact]
    public async Task UpdateQuantity_WhenPersistenceFails_ReturnsGenericServerErrorWithoutInternalDetails()
    {
        Authenticate();
        const string internalDetails = "Internal connection failure: test-database-host";
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException(internalDetails));

        using var response = await _client.PatchAsJsonAsync(Endpoint, new { quantity = 3 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("An unexpected error occurred while updating the cart.", body);
        Assert.DoesNotContain(internalDetails, body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }

    [Fact]
    public async Task GetActiveCart_ReturnsRequestedPageWithFullCartTotalAndCurrentStock()
    {
        Authenticate();
        var firstItem = _cart.Items.Single();
        firstItem.Id = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
        firstItem.CreatedOn = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var product = new Product
        {
            Id = Guid.NewGuid(), ProductCode = "TEST-002", ProductName = "Second product",
            Description = "Test product description", CostPrice = 20m, InStock = 1
        };
        _cart.Items.Add(new CartItem
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            CreatedOn = firstItem.CreatedOn.AddMinutes(1),
            CartId = _cart.Id, ProductId = product.Id, Product = product, Quantity = 2
        });
        _repository.Setup(repository => repository.GetActiveByOwnerAsync(OwnerUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_cart);

        using var response = await _client.GetAsync("/api/v1/carts?pageNumber=2&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cart = await response.Content.ReadFromJsonAsync<ActiveCartResponseDto>();
        Assert.NotNull(cart);
        Assert.Equal(_cart.Id, cart.Id);
        Assert.Equal(52.50m, cart.Total);
        Assert.Equal(2, cart.Items.TotalItems);
        Assert.Equal(2, cart.Items.TotalPages);
        var item = Assert.Single(cart.Items.Items);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(product.ProductName, item.ProductName);
        Assert.True(item.IsAvailable);
        Assert.False(item.HasSufficientStock);
        VerifyNotSaved();
    }

    [Fact]
    public async Task GetActiveCart_WithoutAnOwnedActiveCart_ReturnsEmptyCart()
    {
        Authenticate(uid: "another-customer");
        _repository.Setup(repository => repository.GetActiveByOwnerAsync(OwnerUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_cart);

        var cart = await _client.GetFromJsonAsync<ActiveCartResponseDto>("/api/v1/carts");

        Assert.NotNull(cart);
        Assert.Null(cart.Id);
        Assert.Empty(cart.Items.Items);
        Assert.Equal(0m, cart.Total);
        _repository.Verify(repository =>
            repository.GetActiveByOwnerAsync("another-customer", It.IsAny<CancellationToken>()), Times.Once);
        VerifyNotSaved();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 101)]
    public async Task GetActiveCart_WithInvalidPagination_ReturnsBadRequest(int pageNumber, int pageSize)
    {
        Authenticate();

        using var response = await _client.GetAsync($"/api/v1/carts?pageNumber={pageNumber}&pageSize={pageSize}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetActiveCart_WithoutToken_ReturnsUnauthorized()
    {
        using var response = await _client.GetAsync("/api/v1/carts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task AddProduct_WhenAnotherRequestCreatedTheActiveCart_ReturnsConflict()
    {
        Authenticate();
        var product = _cart.Items.Single().Product;
        _repository.Setup(repository => repository.GetProductAsync(product.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(product);
        _repository.Setup(repository => repository.GetOwnerIdAsync(OwnerUid, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        _repository.Setup(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStateException("An active cart already exists. Retry the request."));

        using var response = await _client.PostAsJsonAsync("/api/v1/carts/items",
            new { productId = product.Id, quantity = 1 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        _repository.Verify(repository => repository.AddAsync(
            It.IsAny<Cart>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }

    private void Authenticate(string uid = OwnerUid, string role = "Customer", DateTime? expires = null)
    {
        var token = new JwtSecurityToken(
            issuer: "cart-tests", audience: "cart-tests",
            claims: new[] { new Claim("user_id", uid), new Claim("role", role) },
            expires: expires ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)), SecurityAlgorithms.HmacSha256));
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));
    }

    private void VerifyNotSaved()
    {
        _repository.Verify(repository => repository.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
