using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using TeamsAutoJoin.Application.Interfaces;
using TeamsAutoJoin.Application.Models;

namespace TeamsAutoJoin.Infrastructure.Services;

public class GraphMeetingService : IGraphMeetingService
{
  private readonly IGraphAuthService _authService;
  private readonly HttpClient _httpClient;

  public GraphMeetingService(IGraphAuthService authService, HttpClient httpClient)
  {
    _authService = authService;
    _httpClient = httpClient;
  }

  // Obtener reuniones próximas de un usuario
  public async Task<string> GetUpcomingMeetingsAsync(string userPrincipalName)
  {
    var token = await _authService.GetAccessTokenAsync();

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

    var url = $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(userPrincipalName)}/onlineMeetings";

    var response = await _httpClient.GetAsync(url);

    if (!response.IsSuccessStatusCode)
    {
      Console.WriteLine($"No se pudo obtener reuniones para {userPrincipalName}. StatusCode: {response.StatusCode}");
      return "{}";
    }

    return await response.Content.ReadAsStringAsync();
  }

  // Obtener detalle de una reunión
  public async Task<string> GetMeetingAsync(string userPrincipalName, string meetingId)
  {
    var token = await _authService.GetAccessTokenAsync();

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

    var response = await _httpClient.GetAsync(
        $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(userPrincipalName)}/onlineMeetings/{meetingId}"
    );

    response.EnsureSuccessStatusCode();

    return await response.Content.ReadAsStringAsync();
  }

  // Obtener reuniones de múltiples usuarios
  public async Task<Dictionary<string, string>> GetAllUsersMeetingsAsync(List<string> userPrincipalNames)
  {
    var allMeetings = new Dictionary<string, string>();

    foreach (var upn in userPrincipalNames)
    {
      var meetings = await GetUpcomingMeetingsAsync(upn);
      allMeetings.Add(upn, meetings);
    }

    return allMeetings;
  }

  // Obtener reuniones próximas con Join URL
  public async Task<List<MeetingInfo>> GetUpcomingMeetingsWithLinksAsync(List<string> userPrincipalNames)
  {
    var meetingsList = new List<MeetingInfo>();

    var token = await _authService.GetAccessTokenAsync();

    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

    foreach (var upn in userPrincipalNames)
    {
      try
      {
        var start = DateTime.UtcNow.ToString("o");
        var end = DateTime.UtcNow.AddDays(7).ToString("o");

        var url =
            $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(upn)}/calendarView" +
            $"?startDateTime={start}&endDateTime={end}";

        Console.WriteLine($"Consultando calendario de: {upn}");
        Console.WriteLine($"URL: {url}");

        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
          Console.WriteLine($"No se pudo obtener reuniones para {upn}. StatusCode: {response.StatusCode}");
          continue;
        }

        var content = await response.Content.ReadAsStringAsync();
        var json = JsonDocument.Parse(content);

        if (!json.RootElement.TryGetProperty("value", out var events))
          continue;

        foreach (var ev in events.EnumerateArray())
        {


          string? joinUrl = null;

          // Caso 1: onlineMeeting.joinUrl
          if (ev.TryGetProperty("onlineMeeting", out var onlineMeeting) &&
              onlineMeeting.ValueKind == JsonValueKind.Object &&
              onlineMeeting.TryGetProperty("joinUrl", out var joinUrlProp))
          {
            joinUrl = joinUrlProp.GetString();
          }

          // Caso 2: fallback a onlineMeetingUrl
          if (string.IsNullOrEmpty(joinUrl) &&
              ev.TryGetProperty("onlineMeetingUrl", out var meetingUrlProp))
          {
            joinUrl = meetingUrlProp.GetString();
          }

          if (string.IsNullOrEmpty(joinUrl))
            continue;

          if (!ev.TryGetProperty("start", out var startObj))
            continue;

          if (!startObj.TryGetProperty("dateTime", out var startTimeProp))
            continue;

          var startTimeStr = startTimeProp.GetString();
          var timeZone = startObj.TryGetProperty("timeZone", out var tzProp)
              ? tzProp.GetString()
              : "UTC";

          if (string.IsNullOrEmpty(startTimeStr))
            continue;

          var parsedTime = DateTime.Parse(startTimeStr);
          DateTime startTime;

          try
          {
            var sourceZone = TimeZoneInfo.FindSystemTimeZoneById(timeZone!);
            startTime = TimeZoneInfo.ConvertTime(parsedTime, sourceZone, TimeZoneInfo.Local);
          }
          catch
          {
            startTime = parsedTime.ToLocalTime();
          }

          if (startTime > DateTime.Now.AddMinutes(-10))
          {
            meetingsList.Add(new MeetingInfo
            {
              UserPrincipalName = upn,
              Id = ev.GetProperty("id").GetString(),
              Subject = ev.TryGetProperty("subject", out var subjectProp)
                    ? subjectProp.GetString()
                    : "Sin título",
              JoinUrl = joinUrl,
              StartTime = startTime
            });
          }
        }
      }
      catch (Exception ex)
      {
        Console.WriteLine($"Error procesando usuario {upn}: {ex.Message}");
      }
    }

    return meetingsList;
  }
}
