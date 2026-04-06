namespace TeamsAutoJoin.Application.Interfaces;

public interface IGraphUserService
{
  Task<string> GetUsersAsync();
}
