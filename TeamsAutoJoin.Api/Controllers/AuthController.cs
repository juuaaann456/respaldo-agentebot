using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
  private readonly ILogger<AuthController> _logger;

  public AuthController(ILogger<AuthController> logger)
  {
    _logger = logger;
  }

  [HttpGet("callback")]
  public IActionResult Callback([FromQuery] string code, [FromQuery] string? error)
  {
    if (!string.IsNullOrEmpty(error))
    {
      _logger.LogError(">>> Error en callback: {Error}", error);
      return BadRequest(error);
    }

    _logger.LogInformation(">>> Código de autorización recibido: {Code}", code);
    return Ok($"Código recibido: {code} — cópialo y úsalo para obtener el token");
  }
}
