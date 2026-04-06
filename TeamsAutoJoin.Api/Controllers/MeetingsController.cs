using Microsoft.AspNetCore.Mvc;
using TeamsAutoJoin.Application.Interfaces;
using System.Text.Json;
using System.Linq;
using System.Collections.Generic;

namespace TeamsAutoJoin.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MeetingsController : ControllerBase
{
  private readonly IGraphMeetingService _graphMeetingService;
  private readonly IGraphUserService _graphUserService;

  public MeetingsController(
      IGraphMeetingService graphMeetingService,
      IGraphUserService graphUserService)
  {
    _graphMeetingService = graphMeetingService;
    _graphUserService = graphUserService;
  }

  // Reuniones próximas de un usuario específico
  [HttpGet("upcoming/{userPrincipalName}")]
  public async Task<IActionResult> GetUpcomingMeetings(string userPrincipalName)
  {
    var meetings = await _graphMeetingService.GetUpcomingMeetingsAsync(userPrincipalName);
    return Ok(meetings);
  }

  // Detalle de una reunión específica
  [HttpGet("{userPrincipalName}/{meetingId}")]
  public async Task<IActionResult> GetMeeting(string userPrincipalName, string meetingId)
  {
    var meeting = await _graphMeetingService.GetMeetingAsync(userPrincipalName, meetingId);
    return Ok(meeting);
  }

  // Reuniones de todos los usuarios del tenant
  [HttpGet("all-upcoming")]
  public async Task<IActionResult> GetAllUsersUpcomingMeetings()
  {
    var usersList = await GetAllUserUPNsAsync();
    var allMeetings = await _graphMeetingService.GetAllUsersMeetingsAsync(usersList);
    return Ok(allMeetings);
  }

  // Reuniones próximas de todos los usuarios con link de unión
  [HttpGet("all-upcoming-links")]
  public async Task<IActionResult> GetAllUsersUpcomingMeetingsWithLinks()
  {
    var usersList = await GetAllUserUPNsAsync();
    var meetings = await _graphMeetingService.GetUpcomingMeetingsWithLinksAsync(usersList);
    return Ok(meetings);
  }

  // 🔹 Helper para obtener UPNs completos y filtrar nulos
  private async Task<List<string>> GetAllUserUPNsAsync()
  {
    var usersJson = await _graphUserService.GetUsersAsync();
    var usersObj = JsonSerializer.Deserialize<JsonElement>(usersJson);
    return usersObj.GetProperty("value").EnumerateArray()
        .Select(u => u.GetProperty("userPrincipalName").GetString())
        .Where(upn => !string.IsNullOrEmpty(upn))
        .ToList();
  }
}
