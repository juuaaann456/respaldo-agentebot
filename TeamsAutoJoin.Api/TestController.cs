using Microsoft.AspNetCore.Mvc;
using TeamsAutoJoin.Application.Interfaces;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/test")]
public class TestController : ControllerBase
{
  private readonly IGraphAuthService _authService;

  public TestController(IGraphAuthService authService)
  {
    _authService = authService;
  }

  [HttpGet("token")]
  public async Task<IActionResult> GetToken()
  {
    var token = await _authService.GetAccessTokenAsync();
    return Ok(token);
  }
}
