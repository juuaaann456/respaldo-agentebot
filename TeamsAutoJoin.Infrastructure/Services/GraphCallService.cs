using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TeamsAutoJoin.Infrastructure.Services;

public class GraphCallService
{
  private readonly HttpClient _httpClient;
  private readonly ILogger<GraphCallService> _logger;
  private readonly DelegatedAuthService _delegatedAuth;
  private readonly string _callbackUri;

  public GraphCallService(
      HttpClient httpClient,
      IConfiguration config,
      ILogger<GraphCallService> logger,
      DelegatedAuthService delegatedAuth)
  {
    _httpClient = httpClient;
    _logger = logger;
    _delegatedAuth = delegatedAuth;
    _callbackUri = config["Bot:CallbackUri"]!;
  }

  public async Task JoinMeetingAsync(string joinUrl, string botId)
  {
    try
    {
      _logger.LogInformation(">>> Uniéndose via Graph: {Url}", joinUrl);

      var token = await _delegatedAuth.GetAccessTokenAsync();
      _httpClient.DefaultRequestHeaders.Authorization =
          new AuthenticationHeaderValue("Bearer", token);

      // Entrar directamente con el joinUrl sin consultar detalles
      var body = new
      {
        startDateTime = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"),
        subject = "Bot joining meeting"
      };

      var json = JsonSerializer.Serialize(body);
      var content = new StringContent(json, Encoding.UTF8, "application/json");

      // Usar joinUrl directamente para crear una instancia de la reunión
      var response = await _httpClient.PostAsync(
          $"https://graph.microsoft.com/v1.0/me/onlineMeetings/createOrGet",
          content);

      var responseBody = await response.Content.ReadAsStringAsync();
      _logger.LogInformation(">>> Response: {Code} {Body}",
          response.StatusCode, responseBody);
    }
    catch (Exception ex)
    {
      _logger.LogError(ex, ">>> Excepción: {Message}", ex.Message);
      throw;
    }
  }

  private static string ExtractThreadId(string joinUrl)
  {
    try
    {
      var path = Uri.UnescapeDataString(new Uri(joinUrl).AbsolutePath);
      var parts = path.Split('/');
      return parts.FirstOrDefault(p => p.Contains("meeting_")) ?? "";
    }
    catch { return ""; }
  }

  private static string ExtractTenantId(string joinUrl)
  {
    try
    {
      var uri = new Uri(joinUrl);
      var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
      var context = query["context"] ?? "";
      var decoded = Uri.UnescapeDataString(context);
      using var doc = JsonDocument.Parse(decoded);
      return doc.RootElement.GetProperty("Tid").GetString() ?? "";
    }
    catch { return ""; }
  }

  private static string ExtractOid(string joinUrl)
  {
    try
    {
      var uri = new Uri(joinUrl);
      var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
      var context = query["context"] ?? "";
      var decoded = Uri.UnescapeDataString(context);
      using var doc = JsonDocument.Parse(decoded);
      return doc.RootElement.GetProperty("Oid").GetString() ?? "";
    }
    catch { return ""; }
  }

  private static string ExtractMeetingToken(string joinUrl)
  {
    try
    {
      var uri = new Uri(joinUrl);
      var path = uri.AbsolutePath;
      var parts = path.Split('/');
      return parts.LastOrDefault(p => !string.IsNullOrEmpty(p)) ?? "0";
    }
    catch { return "0"; }
  }
}
