using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Domain.Enums;

namespace Qatu.Controllers;

[ApiController]
[Route("/api/v1/salespersons")]
public class SalespersonController(ISalespersonService salespersonService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResponse<SalespersonResponseDto>>> GetByPagination(
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await salespersonService.GetByPaginationAsync(pageNumber, pageSize, cancellationToken);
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
        catch (Exception)
        {
            return StatusCode(500, new { Message = "An unexpected error occurred while retrieving the salespersons" });
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SalespersonResponseDto>> GetById(Guid id,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await salespersonService.GetSalespersonByIdAsync(id, cancellationToken);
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
        catch (Exception)
        {
            return StatusCode(500, new { Message = "An unexpected error occurred while retrieving the salesperson" });
        }
    }
    
    [HttpGet("me")]
    [Authorize(Roles = nameof(UserRole.Salesperson))]
    public async Task<ActionResult<SalespersonResponseDto>> GetByFirebaseId(CancellationToken cancellationToken = default)
    {
        try
        {
            var firebaseUid = User.FindFirst("user_id")?.Value;
            if (string.IsNullOrWhiteSpace(firebaseUid)) return Unauthorized();
            var request = await salespersonService.GetSalespersonByFirebaseIdAsync(firebaseUid, cancellationToken);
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
        catch (Exception)
        {
            return StatusCode(500, new { Message = "An unexpected error occurred while retrieving the salesperson" });
        }
    }
}