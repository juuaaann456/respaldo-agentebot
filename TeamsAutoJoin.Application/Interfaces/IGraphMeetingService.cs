using System.Collections.Generic;
using System.Threading.Tasks;
using TeamsAutoJoin.Application.Models;

namespace TeamsAutoJoin.Application.Interfaces;

public interface IGraphMeetingService
{
  Task<string> GetUpcomingMeetingsAsync(string userPrincipalName);

  Task<string> GetMeetingAsync(string userPrincipalName, string meetingId);

  Task<Dictionary<string, string>> GetAllUsersMeetingsAsync(List<string> userPrincipalNames);

  Task<List<MeetingInfo>> GetUpcomingMeetingsWithLinksAsync(List<string> userPrincipalNames);
}
