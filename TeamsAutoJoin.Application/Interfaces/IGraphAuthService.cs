namespace TeamsAutoJoin.Application.Interfaces;

public interface IGraphAuthService
{
  Task<string> GetAccessTokenAsync();
  Task<string> GetBotAccessTokenAsync();
}
