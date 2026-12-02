using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;
using Qatu.Domain.Enums;

namespace Qatu.Controllers;

[ApiController]
[Route("/api/v1/salesperson-requests")]
public class RequestController(IRequestService requestService) : ControllerBase
{
    [HttpPost]
    [Authorize]
    public async Task<ActionResult<RequestResponseDto>> SaveRequest([FromBody] CreateRequestDto requestDto,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var uid = User.FindFirst("user_id")!.Value;
            var request = await requestService.SaveRequestAsync(requestDto, uid, cancellationToken);
            return Created("/api/v1/salesperson-requests", request);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { message = e.Message });
        }
        catch (InvalidStateException e)
        {
            return Conflict(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpGet("mine")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<RequestResponseDto>>> GetMyRequests(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var uid = User.FindFirst("user_id");
            if (uid == null)
            {
                return Unauthorized();
            }
            var requests = await requestService.GetByFirebaseUidAsync(uid.Value, cancellationToken);
            return Ok(requests);
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<ActionResult<RequestResponseDto>> GetRequestById(Guid id, 
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            var request = await requestService.GetByRequestId(id, cancellationToken);
            return Ok(request);
        }
        catch (InvalidStructureException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (InvalidStateException e)
        {
            return Conflict(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpPatch("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<RequestResponseDto>> UpdateState(Guid id, [FromBody] UpdateStatusRequestDto status,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await requestService.UpdateState(id, status, cancellationToken);
            return Ok(request);
        }
        catch (InvalidStructureException exception)
        {
            return BadRequest(new { message = exception.Message });
        }
        catch (NotFoundException e)
        {
            return NotFound(new { Message = e.Message });
        }
        catch (InvalidStateException e)
        {
            return Conflict(new { Message = e.Message });
        }
        catch (Exception e)
        {
            return StatusCode(500, new { e.Message });
        }
    }

    [HttpGet("all")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<ICollection<RequestResponseDto>>> GetAllRequests(
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await requestService.GetAllAsync(cancellationToken);
            return Ok(request);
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

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PagedResponse<RequestResponseDto>>> GetAllRequests(
        [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = await requestService.GetByPaginationAsync(pageNumber, pageSize, cancellationToken);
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

}
