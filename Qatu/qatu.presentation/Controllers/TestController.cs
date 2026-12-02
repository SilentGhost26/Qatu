using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Qatu.Controllers;

[ApiController]
[Route("/api/v1/test")]
public class TestController : ControllerBase
{
    [HttpGet]
    public ActionResult<string> Test()
    {
        return Ok("The server is running");
    }

    [HttpGet("test-auth")]
    [Authorize(Roles = "Admin")]
    public ActionResult<string> TestAuth()
    {
        return Ok("Authentication is working");
    }
}