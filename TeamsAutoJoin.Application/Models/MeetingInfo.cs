namespace TeamsAutoJoin.Application.Models
{
  public class MeetingInfo
  {
    public string UserPrincipalName { get; set; }
    public string Id { get; set; }
    public string Subject { get; set; }
    public string JoinUrl { get; set; }
    public DateTime StartTime { get; set; }
  }
}
