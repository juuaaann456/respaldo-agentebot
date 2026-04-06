using Microsoft.AspNetCore.Mvc;
using TeamsAutoJoin.Infrastructure.Services;

namespace TeamsAutoJoin.Api.Controllers
{
  [ApiController]
  [Route("api/calls")]
  public class CallsController : ControllerBase
  {
    private readonly GraphCallService _callService;

    public CallsController(GraphCallService callService)
    {
      _callService = callService;
    }

    [HttpPost("join")]
    public async Task<IActionResult> JoinMeeting([FromBody] JoinMeetingRequest request)
    {
      if (string.IsNullOrEmpty(request.JoinUrl) || string.IsNullOrEmpty(request.UserId))
      {
        return BadRequest("Faltan parámetros: joinUrl o userId.");
      }

      await _callService.JoinMeetingAsync(request.JoinUrl, request.UserId);

      return Ok("Intentando unirse...");
    }
  }

  // DTO para recibir los parámetros desde la petición
  public class JoinMeetingRequest
  {
    public string JoinUrl { get; set; } = null!;
    public string UserId { get; set; } = null!;
  }
}
