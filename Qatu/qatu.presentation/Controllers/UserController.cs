using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;

namespace Qatu.Controllers;

/// <summary>
/// Registers authenticated Firebase users in Qatu.
/// </summary>
/// <param name="userService">The user registration service.</param>
[ApiController]
[Route("/api/v1/users")]
public class UserController(IUserService userService) : ControllerBase
{
    /// <summary>
    /// Creates or resumes registration for the authenticated user and synchronizes its role.
    /// </summary>
    /// <param name="request">The required profile information.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>The registered user, a validation error, or a generic failure response.</returns>
    [HttpPost("register")]
    [ProducesResponseType<UserResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    [Authorize]
    public async Task<ActionResult<UserResponseDto>> SaveUser([FromBody] UserRegisterDto request,
        CancellationToken ct = default)
    {
        try
        {
            var uid = User.FindFirst("user_id")!.Value;
            var email = User.FindFirst("email")!.Value;
            var user = await userService.RegisterAsync(request, uid, email, ct);
            return Created("/api/v1/users/register", user);
        }
        catch (InvalidStructureException e)
        {
            return BadRequest(new { message = e.Message });
        }
        catch (Exception)
        {
            return StatusCode(500, new { message = "An unexpected error occurred while registering the user." });
        }
    }
}
