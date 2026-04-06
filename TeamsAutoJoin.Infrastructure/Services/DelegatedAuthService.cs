using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text.Json;

namespace TeamsAutoJoin.Infrastructure.Services;

public class DelegatedAuthService
{
  private readonly HttpClient _httpClient;
  private readonly ILogger<DelegatedAuthService> _logger;
  private readonly string _clientId;
  private readonly string _clientSecret;
  private readonly string _tenantId;
  private string _refreshToken;

  public DelegatedAuthService(
      HttpClient httpClient,
      IConfiguration config,
      ILogger<DelegatedAuthService> logger)
  {
    _httpClient = httpClient;
    _logger = logger;
    _clientId = config["AzureAd:ClientId"]!;
    _clientSecret = config["AzureAd:ClientSecret"]!;
    _tenantId = config["AzureAd:TenantId"]!;
    _refreshToken = config["DelegatedAuth:RefreshToken"]!;
  }

  public async Task<string> GetAccessTokenAsync()
  {
    var body = new FormUrlEncodedContent(new Dictionary<string, string>
    {
      ["client_id"] = _clientId,
      ["client_secret"] = _clientSecret,
      ["grant_type"] = "refresh_token",
      ["refresh_token"] = _refreshToken,
      ["scope"] = "https://graph.microsoft.com/OnlineMeetings.ReadWrite https://graph.microsoft.com/Calendars.Read offline_access"
    });
    var response = await _httpClient.PostAsync(
        $"https://login.microsoftonline.com/{_tenantId}/oauth2/v2.0/token",
        body);

    var json = await response.Content.ReadAsStringAsync();

    if (!response.IsSuccessStatusCode)
    {
      _logger.LogError(">>> Error obteniendo token delegado: {Json}", json);
      throw new Exception($"Error obteniendo token: {json}");
    }

    using var doc = JsonDocument.Parse(json);

    // Actualizar el refresh token si viene uno nuevo
    if (doc.RootElement.TryGetProperty("refresh_token", out var newRefresh))
      _refreshToken = newRefresh.GetString()!;

    return doc.RootElement.GetProperty("access_token").GetString()!;
  }
}
