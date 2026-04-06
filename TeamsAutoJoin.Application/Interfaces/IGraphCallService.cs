namespace TeamsAutoJoin.Application.Interfaces;

public interface IGraphCallService
{
  Task JoinMeetingAsync(string joinUrl);
}
