using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.Options;
using Moq;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Controllers;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.presentation.controllers;

public class ProductControllerTests
{
    private readonly Mock<IProductService> _service = new();

    [Fact]
    public async Task GetAllProducts_WithValidParameters_ReturnsPagedResponseAndPassesFilter()
    {
        var response = CreateResponse();
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        var controller = new ProductController(_service.Object);

        _service
            .Setup(service => service.GetByPaginationAsync(
                2, 10, ProductCategory.General, token))
            .ReturnsAsync(response);

        var actionResult = await controller.GetAllProducts(
            2, 10, ProductCategory.General, token);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status200OK, okResult.StatusCode);
        Assert.Same(response, okResult.Value);
        _service.Verify(
            service => service.GetByPaginationAsync(
                2, 10, ProductCategory.General, token),
            Times.Once);
    }

    [Fact]
    public async Task GetAllProducts_WithInvalidPagination_ReturnsBadRequest()
    {
        var controller = new ProductController(_service.Object);

        _service
            .Setup(service => service.GetByPaginationAsync(
                0, 10, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStructureException(
                "PageNumber must be greater than or equal to 1"));

        var actionResult = await controller.GetAllProducts(0, 10);

        var badRequestResult = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequestResult.StatusCode);
    }

    [Fact]
    public async Task GetAllProducts_WhenServiceThrowsNotFound_ReturnsNotFound()
    {
        var controller = new ProductController(_service.Object);

        _service
            .Setup(service => service.GetByPaginationAsync(
                1, 10, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Products not found"));

        var actionResult = await controller.GetAllProducts(1, 10);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task GetAllProducts_WhenServiceFailsUnexpectedly_ReturnsInternalServerError()
    {
        var controller = new ProductController(_service.Object);

        _service
            .Setup(service => service.GetByPaginationAsync(
                1, 10, null, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Unexpected failure"));

        var actionResult = await controller.GetAllProducts(1, 10);

        var errorResult = Assert.IsType<ObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status500InternalServerError, errorResult.StatusCode);
    }

    [Fact]
    public async Task GetMyProducts_WithAuthenticatedSalesperson_ReturnsOwnProducts()
    {
        var controller = CreateControllerWithUser("salesperson-uid");
        ICollection<ProductResponseDto> products = [CreateProductResponse()];
        _service
            .Setup(service => service.GetByFirebaseIdAsync(
                "salesperson-uid", It.IsAny<CancellationToken>()))
            .ReturnsAsync(products);

        var actionResult = await controller.GetMyProducts();

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Same(products, okResult.Value);
        _service.Verify(service => service.GetByFirebaseIdAsync(
            "salesperson-uid", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetMyProducts_WithoutUserIdClaim_ReturnsUnauthorizedWithoutCallingService()
    {
        var controller = CreateControllerWithUser(null);

        var actionResult = await controller.GetMyProducts();

        Assert.IsType<UnauthorizedResult>(actionResult.Result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveProduct_WithValidMultipartForm_MapsFilesAndReturnsCreatedAtProductRoute()
    {
        var controller = CreateControllerWithUser("salesperson-uid");
        var expected = CreateProductResponse();
        CreateProductDto? capturedDto = null;
        using var mainContent = new MemoryStream([1, 2, 3]);
        using var detailContent = new MemoryStream([4, 5]);
        var request = new CreateProductForm
        {
            ProductName = "Test product",
            Category = ProductCategory.Technology,
            MainImage = CreateFormFile(mainContent, "main.jpg"),
            CostPrice = 80m,
            MarkupPercentage = 25m,
            Stock = 5,
            Description = "Test description",
            DetailImages = [CreateFormFile(detailContent, "detail.jpg")]
        };
        _service
            .Setup(service => service.SaveProductAsync(
                It.IsAny<CreateProductDto>(),
                "salesperson-uid",
                It.IsAny<CancellationToken>()))
            .Callback<CreateProductDto, string, CancellationToken>((dto, _, _) => capturedDto = dto)
            .ReturnsAsync(expected);

        var actionResult = await controller.SaveProduct(request);

        var createdResult = Assert.IsType<CreatedAtActionResult>(actionResult.Result);
        Assert.Equal(nameof(ProductController.GetProductById), createdResult.ActionName);
        Assert.Equal(expected.Id, createdResult.RouteValues!["productId"]);
        Assert.Same(expected, createdResult.Value);
        Assert.NotNull(capturedDto);
        Assert.Equal("main.jpg", capturedDto.MainImage.FileName);
        Assert.Equal(3, capturedDto.MainImage.Length);
        Assert.Equal("detail.jpg", Assert.Single(capturedDto.DetailImages).FileName);
        Assert.Equal(25m, capturedDto.MarkupPercentage);
    }

    [Fact]
    public async Task SaveProduct_WhenServiceRejectsStructure_ReturnsBadRequest()
    {
        var controller = CreateControllerWithUser("salesperson-uid");
        using var content = new MemoryStream([1]);
        var request = CreateProductFormRequest(CreateFormFile(content, "main.jpg"));
        _service
            .Setup(service => service.SaveProductAsync(
                It.IsAny<CreateProductDto>(),
                "salesperson-uid",
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidStructureException("invalid product"));

        var actionResult = await controller.SaveProduct(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithAuthenticatedOwner_ReturnsUpdatedProduct()
    {
        var controller = CreateControllerWithUser("salesperson-uid");
        var productId = Guid.NewGuid();
        var request = new UpdateProductDto
        {
            ProductName = "Updated product",
            Category = ProductCategory.Home,
            CostPrice = 50m,
            MarkupPercentage = 30m,
            Stock = 4,
            Description = "Updated description"
        };
        var expected = CreateProductResponse(productId);
        _service
            .Setup(service => service.UpdateProductAsync(
                request,
                "salesperson-uid",
                productId,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);

        var actionResult = await controller.UpdateProduct(productId, request);

        var okResult = Assert.IsType<OkObjectResult>(actionResult.Result);
        Assert.Same(expected, okResult.Value);
    }

    [Fact]
    public async Task RemoveProduct_WithAuthenticatedOwner_ReturnsNoContent()
    {
        var controller = CreateControllerWithUser("salesperson-uid");
        var productId = Guid.NewGuid();
        _service
            .Setup(service => service.RemoveProductByIdAsync(
                productId,
                "salesperson-uid",
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var actionResult = await controller.RemoveProduct(productId);

        Assert.IsType<NoContentResult>(actionResult);
        _service.Verify(service => service.RemoveProductByIdAsync(
            productId,
            "salesperson-uid",
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetProductById_WhenProductDoesNotExist_ReturnsNotFound()
    {
        var controller = new ProductController(_service.Object);
        var productId = Guid.NewGuid();
        _service
            .Setup(service => service.GetByIdAsync(productId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("product not found"));

        var actionResult = await controller.GetProductById(productId);

        var notFoundResult = Assert.IsType<NotFoundObjectResult>(actionResult.Result);
        Assert.Equal(StatusCodes.Status404NotFound, notFoundResult.StatusCode);
    }

    [Fact]
    public async Task GetCategories_WithValidRequest_ReturnsTheRequestedResult()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        ICollection<ProductCategory> response = [ProductCategory.General, ProductCategory.Technology];
        _service.Setup(service => service.GetCategoriesAsync(cancellation.Token)).ReturnsAsync(response);

        var result = await CreateControllerWithUser(null).GetCategories(cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetCategoriesAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetCategories_WithInvalidCategoryRequest_ReturnsBadRequest()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetCategoriesAsync(cancellation.Token)).ThrowsAsync(new InvalidStructureException("Request failed."));

        var result = await CreateControllerWithUser(null).GetCategories(cancellation.Token);

        Assert.Equal(400, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetCategories_WithMissingCategories_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetCategoriesAsync(cancellation.Token)).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser(null).GetCategories(cancellation.Token);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetCategories_WithUnexpectedFailure_ReturnsServerError()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetCategoriesAsync(cancellation.Token)).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser(null).GetCategories(cancellation.Token);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetProductById_WithValidRequest_ReturnsTheRequestedResult()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var response = CreateProductResponse(productId);
        _service.Setup(service => service.GetByIdAsync(productId, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateControllerWithUser(null).GetProductById(productId, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetByIdAsync(productId, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetProductById_WithUnexpectedFailure_ReturnsServerError()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetByIdAsync(productId, cancellation.Token)).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser(null).GetProductById(productId, cancellation.Token);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetProductsBySalesperson_WithValidRequest_ReturnsTheRequestedResult()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        ICollection<ProductCustomerResponseDto> response = CreateResponse().Items.ToList();
        _service.Setup(service => service.GetBySalespersonIdAsync(productId, cancellation.Token)).ReturnsAsync(response);

        var result = await CreateControllerWithUser(null).GetProductsBySalesperson(productId, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetBySalespersonIdAsync(productId, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetProductsBySalesperson_WithMissingSalesperson_ReturnsNotFound()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetBySalespersonIdAsync(productId, cancellation.Token)).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser(null).GetProductsBySalesperson(productId, cancellation.Token);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetProductsBySalesperson_WithUnexpectedFailure_ReturnsServerError()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetBySalespersonIdAsync(productId, cancellation.Token)).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser(null).GetProductsBySalesperson(productId, cancellation.Token);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetMyProducts_WhenSalespersonIsMissing_ReturnsNotFound()
    {
        _service.Setup(service => service.GetByFirebaseIdAsync("salesperson-uid", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProducts();

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetMyProducts_WhenServiceFailsUnexpectedly_ReturnsServerError()
    {
        _service.Setup(service => service.GetByFirebaseIdAsync("salesperson-uid", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProducts();

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task GetMyProductById_WithOwnerIdentity_ReturnsTheOwnedProduct()
    {
        using var cancellation = new CancellationTokenSource();
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var response = CreateProductResponse(productId);
        _service.Setup(service => service.GetOwnedByIdAsync(productId, "salesperson-uid", cancellation.Token))
            .ReturnsAsync(response);

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProductById(productId, cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.GetOwnedByIdAsync(productId, "salesperson-uid", cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task GetMyProductById_WithoutIdentity_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        var result = await CreateControllerWithUser(uid).GetMyProductById(Guid.Empty);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }
    [Fact]
    public async Task GetMyProductById_WhenProductBelongsToAnotherSalesperson_ReturnsForbidden()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetOwnedByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ForbiddenException("private-database-host"));

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProductById(productId);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task GetMyProductById_WhenProductIsMissing_ReturnsNotFound()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetOwnedByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new NotFoundException("private-database-host"));

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProductById(productId);

        var error = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal(404, error.StatusCode);
    }

    [Fact]
    public async Task GetMyProductById_WhenServiceFailsUnexpectedly_ReturnsGenericServerError()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        _service.Setup(service => service.GetOwnedByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("private-database-host"));

        var result = await CreateControllerWithUser("salesperson-uid").GetMyProductById(productId);

        var error = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, error.StatusCode);
        Assert.DoesNotContain("private-database-host", System.Text.Json.JsonSerializer.Serialize(error.Value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task SaveProduct_WithoutIdentity_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        using var content = new MemoryStream([1, 2]);
        var request = CreateProductFormRequest(CreateFormFile(content, "main.jpg"));

        var result = await CreateControllerWithUser(uid).SaveProduct(request);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task UpdateProduct_WithoutIdentity_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {
        var request = CreateUpdateRequest();

        var result = await CreateControllerWithUser(uid).UpdateProduct(Guid.Empty, request);

        Assert.IsType<UnauthorizedResult>(result.Result);
        _service.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task RemoveProduct_WithoutIdentity_ReturnsUnauthorizedWithoutCallingService(string? uid)
    {


        var result = await CreateControllerWithUser(uid).RemoveProduct(Guid.Empty);

        Assert.IsType<UnauthorizedResult>(result);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveProduct_WithMissingSalesperson_ReturnsNotFound()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        using var content = new MemoryStream([1, 2]);
        var request = CreateProductFormRequest(CreateFormFile(content, "main.jpg"));
        _service.Setup(service => service.SaveProductAsync(It.IsAny<CreateProductDto>(), "salesperson-uid", It.IsAny<CancellationToken>())).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").SaveProduct(request);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task SaveProduct_WithUnexpectedFailure_ReturnsServerError()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        using var content = new MemoryStream([1, 2]);
        var request = CreateProductFormRequest(CreateFormFile(content, "main.jpg"));
        _service.Setup(service => service.SaveProductAsync(It.IsAny<CreateProductDto>(), "salesperson-uid", It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").SaveProduct(request);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithInvalidProductData_ReturnsBadRequest()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = CreateUpdateRequest();
        _service.Setup(service => service.UpdateProductAsync(request, "salesperson-uid", productId, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidStructureException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").UpdateProduct(productId, request);

        Assert.Equal(400, Assert.IsType<BadRequestObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithAnotherSalespersonsProduct_ReturnsForbidden()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = CreateUpdateRequest();
        _service.Setup(service => service.UpdateProductAsync(request, "salesperson-uid", productId, It.IsAny<CancellationToken>())).ThrowsAsync(new ForbiddenException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").UpdateProduct(productId, request);

        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public async Task UpdateProduct_WithMissingProduct_ReturnsNotFound()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = CreateUpdateRequest();
        _service.Setup(service => service.UpdateProductAsync(request, "salesperson-uid", productId, It.IsAny<CancellationToken>())).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").UpdateProduct(productId, request);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task UpdateProduct_WithUnexpectedFailure_ReturnsServerError()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var request = CreateUpdateRequest();
        _service.Setup(service => service.UpdateProductAsync(request, "salesperson-uid", productId, It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").UpdateProduct(productId, request);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result.Result).StatusCode);
    }

    [Fact]
    public async Task RemoveProduct_WithAnotherSalespersonsProduct_ReturnsForbidden()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _service.Setup(service => service.RemoveProductByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>())).ThrowsAsync(new ForbiddenException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").RemoveProduct(productId);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task RemoveProduct_WithMissingProduct_ReturnsNotFound()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _service.Setup(service => service.RemoveProductByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>())).ThrowsAsync(new NotFoundException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").RemoveProduct(productId);

        Assert.Equal(404, Assert.IsType<NotFoundObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task RemoveProduct_WithUnexpectedFailure_ReturnsServerError()
    {
        var productId = Guid.Parse("11111111-1111-1111-1111-111111111111");

        _service.Setup(service => service.RemoveProductByIdAsync(productId, "salesperson-uid", It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Request failed."));

        var result = await CreateControllerWithUser("salesperson-uid").RemoveProduct(productId);

        Assert.Equal(500, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task SaveProduct_WhenSavingFails_DisposesEveryOpenedImageStream()
    {
        using var main = new MemoryStream([1, 2]);
        using var detail = new MemoryStream([3, 4]);
        var request = CreateProductFormRequest(CreateFormFile(main, "main.jpg"));
        request.DetailImages = [CreateFormFile(detail, "detail.jpg")];
        CreateProductDto? captured = null;
        _service.Setup(service => service.SaveProductAsync(It.IsAny<CreateProductDto>(), "salesperson-uid", It.IsAny<CancellationToken>()))
            .Callback<CreateProductDto, string, CancellationToken>((dto, _, _) => captured = dto)
            .ThrowsAsync(new InvalidStructureException("Invalid image."));

        var result = await CreateControllerWithUser("salesperson-uid").SaveProduct(request);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.NotNull(captured);
        Assert.Throws<ObjectDisposedException>(() => captured.MainImage.Content.ReadByte());
        Assert.Throws<ObjectDisposedException>(() => Assert.Single(captured.DetailImages).Content.ReadByte());
    }

    [Fact]
    public async Task Search_WithCombinedFiltersAndSorting_ForwardsOneValidatedQuery()
    {
        using var cancellation = new CancellationTokenSource();
        var response = CreateResponse();
        _service.Setup(service => service.SearchAsync(It.Is<qatu.domain.model.ProductSearchCriteria>(criteria =>
                criteria.SearchTerm == "green tea" && criteria.Category == ProductCategory.General &&
                criteria.MinPrice == 10m && criteria.MaxPrice == 50m && criteria.Page == 2 && criteria.PageSize == 10 &&
                criteria.SortBy == ProductSortField.Price && criteria.SortDirection == SortDirection.Desc), cancellation.Token))
            .ReturnsAsync(response);

        var result = await CreateControllerWithUser(null).Search(
            " green tea ", "general", 10m, 50m, 2, 10, "price", "desc", cancellation.Token);

        Assert.Same(response, Assert.IsType<OkObjectResult>(result.Result).Value);
        _service.Verify(service => service.SearchAsync(It.IsAny<qatu.domain.model.ProductSearchCriteria>(), cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(-1, 10, 1, 20, null, "name", "asc", "minPrice")]
    [InlineData(0, -1, 1, 20, null, "name", "asc", "maxPrice")]
    [InlineData(20, 10, 1, 20, null, "name", "asc", "minPrice")]
    [InlineData(0, 10, 0, 20, null, "name", "asc", "page")]
    [InlineData(0, 10, 1, 101, null, "name", "asc", "pageSize")]
    [InlineData(0, 10, 1, 20, "unknown", "name", "asc", "category")]
    [InlineData(0, 10, 1, 20, null, "unknown", "asc", "sortBy")]
    [InlineData(0, 10, 1, 20, null, "name", "unknown", "sortDirection")]
    public async Task Search_WithInvalidCriteria_ReturnsFieldValidationWithoutSearching(
        decimal minimum, decimal maximum, int page, int pageSize, string? category, string sort, string direction, string field)
    {
        var result = await CreateControllerWithUser(null).Search(null, category, minimum, maximum, page, pageSize, sort, direction);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
        Assert.Contains(field, Assert.IsType<ValidationProblemDetails>(error.Value).Errors.Keys);
        _service.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Search_WithODataOptions_RejectsTheRequestBeforeCallingService()
    {
        var controller = CreateControllerWithUser(null);
        controller.HttpContext.Request.QueryString = new QueryString("?$top=5");

        var result = await controller.Search(null, null, null, null);

        var error = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(400, error.StatusCode);
        Assert.Contains("$query", Assert.IsType<ValidationProblemDetails>(error.Value).Errors.Keys);
        _service.VerifyNoOtherCalls();
    }

    private static UpdateProductDto CreateUpdateRequest()
    {
        return new UpdateProductDto { ProductName = "Updated tea", Category = ProductCategory.General,
            CostPrice = 10m, MarkupPercentage = 25m, Stock = 5, Description = "Updated tea box" };
    }

    private static PagedResponse<ProductCustomerResponseDto> CreateResponse()
    {
        return new PagedResponse<ProductCustomerResponseDto>
        {
            Items =
            [
                new ProductCustomerResponseDto
                {
                    ProductCode = "PROD-001",
                    ProductName = "Test product",
                    Category = ProductCategory.General,
                    CostPrice = 10m,
                    InStock = 5,
                    Description = "Test description",
                    SalespersonId = Guid.NewGuid()
                }
            ],
            PageNumber = 2,
            PageSize = 10,
            TotalItems = 11,
            TotalPages = 2
        };
    }

    private ProductController CreateControllerWithUser(string? firebaseUid)
    {
        var claims = firebaseUid is null
            ? Array.Empty<Claim>()
            : [new Claim("user_id", firebaseUid), new Claim(ClaimTypes.Role, "Salesperson")];
        var controller = new ProductController(_service.Object)
        {
            ProblemDetailsFactory = new DefaultProblemDetailsFactory(
                Options.Create(new ApiBehaviorOptions()), Options.Create(new ProblemDetailsOptions())),
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuthentication"))
                }
            }
        };

        return controller;
    }

    private static ProductResponseDto CreateProductResponse(Guid? id = null)
    {
        return new ProductResponseDto
        {
            Id = id ?? Guid.NewGuid(),
            ProductCode = "QAT-TEST",
            ProductName = "Test product",
            Category = ProductCategory.General,
            CostPrice = 80m,
            MarkupPercentage = 25m,
            ProfitMarginPercentage = 20m,
            InStock = 5,
            Description = "Test description",
            SalespersonId = Guid.NewGuid()
        };
    }

    private static CreateProductForm CreateProductFormRequest(IFormFile mainImage)
    {
        return new CreateProductForm
        {
            ProductName = "Test product",
            MainImage = mainImage,
            CostPrice = 80m,
            MarkupPercentage = 25m,
            Stock = 5,
            Description = "Test description"
        };
    }

    private static IFormFile CreateFormFile(Stream content, string fileName)
    {
        return new FormFile(content, 0, content.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/jpeg"
        };
    }
}
