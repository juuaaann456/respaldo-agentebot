using Microsoft.AspNetCore.Mvc;
using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Extensions.Logging;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api")]
public class BotController : ControllerBase
{
  private readonly IBotFrameworkHttpAdapter _adapter;
  private readonly IBot _bot;
  private readonly ILogger<BotController> _logger;

  public BotController(
      IBotFrameworkHttpAdapter adapter,
      IBot bot,
      ILogger<BotController> logger)
  {
    _adapter = adapter;
    _bot = bot;
    _logger = logger;
  }

  [HttpPost("messages")]
  public async Task ReceiveMessage()
  {
    _logger.LogInformation(">>> Mensaje recibido en BotController");
    _logger.LogInformation(">>> Content-Type: {CT}", Request.ContentType);
    _logger.LogInformation(">>> Headers: {H}", string.Join(", ", Request.Headers.Select(h => $"{h.Key}={h.Value}")));

    try
    {
      await _adapter.ProcessAsync(Request, Response, _bot);
      _logger.LogInformation(">>> ProcessAsync completado");
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> ERROR: {Message}", ex.Message);
      Response.StatusCode = 500;
      await Response.WriteAsync(ex.Message);
    }
  }
}

