using Azure.Messaging;
using Azure.Messaging.EventGrid;
using Azure.Communication.CallAutomation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/call")]
public class AcsEventsController : ControllerBase
{
  private readonly ILogger<AcsEventsController> _logger;

  public AcsEventsController(ILogger<AcsEventsController> logger)
  {
    _logger = logger;
  }

  [HttpPost("events")]
  public IActionResult ReceiveEvent([FromBody] CloudEvent[] events)
  {
    foreach (var cloudEvent in events)
    {
      var parsed = CallAutomationEventParser.Parse(cloudEvent);

      switch (parsed)
      {
        case CallConnected e:
          _logger.LogInformation(">>> Bot conectado a la llamada: {Id}",
              e.CallConnectionId);
          break;

        case CallDisconnected e:
          _logger.LogInformation(">>> Bot desconectado de la llamada: {Id}",
              e.CallConnectionId);
          break;

        case ParticipantsUpdated e:
          _logger.LogInformation(">>> Participantes actualizados: {Count}",
              e.Participants.Count());
          break;

        default:
          _logger.LogInformation(">>> Evento recibido: {Type}",
              parsed?.GetType().Name ?? cloudEvent.Type);
          break;
      }
    }

    return Ok();
  }
}
