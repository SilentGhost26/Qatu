using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using qatu.domain.model;
using Qatu.Domain.Enums;

namespace Qatu.Controllers;

/// <summary>Exposes product catalog queries and categories.</summary>
/// <param name="productService">The service used to query products.</param>
[ApiController]
[Route("/api/v1/products")]
public class ProductController(IProductService productService) : ControllerBase
{
    /// <summary>Gets a page of products from the customer catalog.</summary>
    /// <param name="pageNumber">The one-based page number.</param>
    /// <param name="pageSize">The number of products, between 1 and 100.</param>
    /// <param name="category">The optional product category.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The requested product page or an error response.</returns>
    [HttpGet]
    public async Task<ActionResult<PagedResponse<ProductCustomerResponseDto>>> GetAllProducts(
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10, [FromQuery] ProductCategory? category = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await productService.GetByPaginationAsync(pageNumber, pageSize, category, cancellationToken);
            return Ok(request);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { Message = e.Message });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    /// <summary>Gets the supported product categories.</summary>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The product categories or an error response.</returns>
    [HttpGet("categories")]
    public async Task<ActionResult<ICollection<ProductCategory>>> GetCategories(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await productService.GetCategoriesAsync(cancellationToken);
            return Ok(request);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { Message = e.Message });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    /// <summary>
    /// Searches products using the requested filters and ordering.
    /// </summary>
    /// <param name="searchTerm">The product name or code to match.</param>
    /// <param name="category">The optional category filter.</param>
    /// <param name="minPrice">The optional minimum sale price.</param>
    /// <param name="maxPrice">The optional maximum sale price.</param>
    /// <param name="page">The one-based page number.</param>
    /// <param name="pageSize">The number of results, between 1 and 100.</param>
    /// <param name="sortBy">The sort field: name, price, or createdOn. Defaults to name.</param>
    /// <param name="sortDirection">The direction: asc or desc. Defaults to asc.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The product page, or validation errors for unsupported input.</returns>
    /// <exception cref="OperationCanceledException">The search operation is canceled.</exception>
    [HttpGet("search")]
    [EndpointSummary("Search catalog products")]
    [EndpointDescription("Filters products by name or product code, category, and price range. SortBy supports name, price (cost plus markup), and createdOn. SortDirection supports asc and desc. Defaults are name and asc. Product ID ascending breaks ties. PostgreSQL applies filters and ordering before pagination (20 by default, up to 100). Responses use PagedResponse. Use /odata/Products for OData queries and responses; OData options are not accepted on this endpoint.")]
    [ProducesResponseType<PagedResponse<ProductCustomerResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<ProductCustomerResponseDto>>> Search(
        [FromQuery] string? searchTerm,
        [FromQuery] string? category,
        [FromQuery, Range(0, double.MaxValue)] decimal? minPrice,
        [FromQuery, Range(0, double.MaxValue)] decimal? maxPrice,
        [FromQuery, Range(1, int.MaxValue)] int page = 1,
        [FromQuery, Range(1, 100)] int pageSize = 20,
        [FromQuery, Description("Sort field: name, price, or createdOn. Defaults to name.")]
        string? sortBy = "name",
        [FromQuery, Description("Sort direction: asc or desc. Defaults to asc.")]
        string? sortDirection = "asc",
        CancellationToken cancellationToken = default)
    {
        if (ControllerContext.HttpContext is { } context && context.Request.Query.Keys.Any(key => key.StartsWith('$')))
        {
            ModelState.AddModelError("$query", "Use /odata/Products for OData query options and responses.");
            return ValidationProblem(ModelState);
        }

        ProductSearchCriteria criteria;
        try
        {
            criteria = new ProductSearchCriteria(searchTerm, category, minPrice, maxPrice, page, pageSize, sortBy, sortDirection);
        }
        catch (ArgumentException exception)
        {
            var parameterName = exception.ParamName switch
            {
                nameof(sortBy) => nameof(sortBy),
                nameof(sortDirection) => nameof(sortDirection),
                nameof(category) => nameof(category),
                nameof(maxPrice) => nameof(maxPrice),
                nameof(page) => nameof(page),
                nameof(pageSize) => nameof(pageSize),
                _ => nameof(minPrice)
            };
            ModelState.AddModelError(parameterName, exception.Message);
            return ValidationProblem(ModelState);
        }

        var result = await productService.SearchAsync(criteria, cancellationToken);
        return Ok(result);
    }
    
    [HttpGet("{productId:guid}")]
    public async Task<ActionResult<ProductResponseDto>> GetProductById(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await productService.GetByIdAsync(productId, cancellationToken));
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    /// <summary>Gets products related to the specified product by name and category.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>Up to four related products, or an error when the product does not exist.</returns>
    [HttpGet("{productId:guid}/recommendations")]
    [ProducesResponseType<ICollection<ProductCustomerResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ICollection<ProductCustomerResponseDto>>> GetRecommendations(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await productService.GetRecommendationsAsync(productId, cancellationToken));
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpGet("salesperson/{salespersonId:guid}")]
    public async Task<ActionResult<ICollection<ProductResponseDto>>> GetProductsBySalesperson(
        Guid salespersonId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var products = await productService.GetBySalespersonIdAsync(salespersonId, cancellationToken);
            return Ok(products);
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpGet("mine")]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    public async Task<ActionResult<ICollection<ProductResponseDto>>> GetMyProducts(
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            var products = await productService.GetByFirebaseIdAsync(firebaseUid, cancellationToken);
            return Ok(products);
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    /// <summary>Gets a product for management by its authenticated owner.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The owned product, or an error when authentication, ownership, or lookup fails.</returns>
    [HttpGet("mine/{productId:guid}")]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    [ProducesResponseType<ProductResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ProductResponseDto>> GetMyProductById(
        Guid productId, CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            return Ok(await productService.GetOwnedByIdAsync(productId, firebaseUid, cancellationToken));
        }
        catch (ForbiddenException)
        {
            return Forbid();
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { Message = "An unexpected error occurred while retrieving the product." });
        }
    }

    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ProductResponseDto>> SaveProduct(
        [FromForm] CreateProductForm request,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        var openedStreams = new List<Stream>();
        try
        {
            var productDto = new CreateProductDto
            {
                ProductName = request.ProductName,
                Category = request.Category,
                MainImage = ToImageDto(request.MainImage, openedStreams),
                CostPrice = request.CostPrice,
                MarkupPercentage = request.MarkupPercentage,
                Stock = request.Stock,
                Description = request.Description,
                DetailImages = request.DetailImages
                    .Select(image => ToImageDto(image, openedStreams))
                    .ToList()
            };

            var product = await productService.SaveProductAsync(productDto, firebaseUid, cancellationToken);
            return CreatedAtAction(nameof(GetProductById), new { productId = product.Id }, product);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { Message = e.Message });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
        finally
        {
            foreach (var stream in openedStreams)
                await stream.DisposeAsync();
        }
    }

    /// <summary>Updates a product owned by the authenticated salesperson.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="request">The updated product fields.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>The updated product, or an error when validation or authorization fails.</returns>
    [HttpPut("{productId:guid}")]
    [ProducesResponseType<ProductResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    public async Task<ActionResult<ProductResponseDto>> UpdateProduct(
        Guid productId,
        [FromBody] UpdateProductDto request,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            var product = await productService.UpdateProductAsync(
                request, firebaseUid, productId, cancellationToken);
            return Ok(product);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { Message = e.Message });
        }
        catch (ForbiddenException)
        {
            return Forbid();
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    /// <summary>Removes a product owned by the authenticated salesperson.</summary>
    /// <param name="productId">The product identifier.</param>
    /// <param name="cancellationToken">The token used to cancel the operation.</param>
    /// <returns>No content on success, or an error when the product is missing or access is denied.</returns>
    [HttpDelete("{productId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    public async Task<IActionResult> RemoveProduct(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var firebaseUid = User.FindFirst("user_id")?.Value;
        if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();

        try
        {
            await productService.RemoveProductByIdAsync(productId, firebaseUid, cancellationToken);
            return NoContent();
        }
        catch (ForbiddenException)
        {
            return Forbid();
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    private static ImageDto ToImageDto(IFormFile image, ICollection<Stream> openedStreams)
    {
        var stream = image.OpenReadStream();
        openedStreams.Add(stream);

        return new ImageDto
        {
            Content = stream,
            FileName = image.FileName,
            ContentType = image.ContentType,
            Length = image.Length
        };
    }
}

public sealed class CreateProductForm
{
    [Required]
    public required string ProductName { get; set; }
    public ProductCategory Category { get; set; } = ProductCategory.General;
    [Required]
    public required IFormFile MainImage { get; set; }
    [Range(0, double.MaxValue)]
    public decimal CostPrice { get; set; }
    [Range(0, double.MaxValue)]
    public decimal MarkupPercentage { get; set; }
    [Range(1, int.MaxValue)]
    public int Stock { get; set; }
    [Required]
    public required string Description { get; set; }
    public ICollection<IFormFile> DetailImages { get; set; } = new List<IFormFile>();
}
