using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Text.Json;
using TeamsAutoJoin.Application.Interfaces;
using TeamsAutoJoin.Infrastructure.Services;

namespace TeamsAutoJoin.Api.Services;

public class AutoJoinMeetingsService : BackgroundService
{
  private readonly IServiceScopeFactory _scopeFactory;
  private readonly HashSet<string> _processedMeetings = new();

  public AutoJoinMeetingsService(IServiceScopeFactory scopeFactory)
  {
    _scopeFactory = scopeFactory;
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    while (!stoppingToken.IsCancellationRequested)
    {
      try
      {
        using var scope = _scopeFactory.CreateScope();
        var userService = scope.ServiceProvider.GetRequiredService<IGraphUserService>();
        var meetingService = scope.ServiceProvider.GetRequiredService<IGraphMeetingService>();
        var browserMeetingService = scope.ServiceProvider.GetRequiredService<BrowserMeetingService>();

        var usersJson = await userService.GetUsersAsync();
        var usersObj = JsonSerializer.Deserialize<JsonElement>(usersJson);
        var userUPNs = usersObj.GetProperty("value")
            .EnumerateArray()
            .Select(u => u.GetProperty("userPrincipalName").GetString())
            .Where(upn => !string.IsNullOrEmpty(upn)
                && upn.Equals("bot@anitacrisanto0gmail.onmicrosoft.com",
                    StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (!userUPNs.Any())
        {
          Console.WriteLine("No se encontraron usuarios.");
          await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
          continue;
        }

        var meetings = await meetingService.GetUpcomingMeetingsWithLinksAsync(userUPNs);

        foreach (var meeting in meetings)
        {
          if (_processedMeetings.Contains(meeting.JoinUrl))
            continue;

          Console.WriteLine($"Reunión detectada: {meeting.Subject}");
          Console.WriteLine($"Inicio: {meeting.StartTime}");
          Console.WriteLine($"Join URL: {meeting.JoinUrl}");

          var timeDiff = meeting.StartTime - DateTime.Now;

          if (timeDiff.TotalMinutes <= 5 && timeDiff.TotalMinutes >= -5)
          {
            Console.WriteLine("Reunión por iniciar. Bot entrando via Graph...");
            _processedMeetings.Add(meeting.JoinUrl);

            
            await browserMeetingService.JoinMeetingAsync(meeting.JoinUrl);
          }
        }
      }
      catch (Exception ex)
      {
        Console.WriteLine($"Error en AutoJoinMeetingsService: {ex.Message}");
      }

      await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
    }
  }
}
