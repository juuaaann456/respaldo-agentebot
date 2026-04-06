using Microsoft.AspNetCore.Mvc;

namespace TeamsAutoJoin.Api.Controllers
{
  [ApiController]
  [Route("api/callback")]
  public class CallbackController : ControllerBase
  {
    [HttpPost]
    public IActionResult ReceiveCallback([FromBody] object data)
    {
      Console.WriteLine("📡 Evento recibido desde Graph:");
      Console.WriteLine(data);

      return Ok();
    }
  }
}
