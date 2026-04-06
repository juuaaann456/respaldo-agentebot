using Microsoft.AspNetCore.Mvc;
using TeamsAutoJoin.Application.Interfaces;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
  private readonly IGraphUserService _graphUserService;

  public UsersController(IGraphUserService graphUserService)
  {
    _graphUserService = graphUserService;
  }

  [HttpGet]
  public async Task<IActionResult> GetUsers()
  {
    var result = await _graphUserService.GetUsersAsync();
    return Ok(result);
  }
}
