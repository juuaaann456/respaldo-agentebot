using Microsoft.Extensions.Configuration;
using System.Text.Json;
using TeamsAutoJoin.Application.Interfaces;

namespace TeamsAutoJoin.Infrastructure.Services;

public class GraphAuthService : IGraphAuthService
{
  private readonly IConfiguration _configuration;
  private readonly HttpClient _httpClient;

  public GraphAuthService(IConfiguration configuration, HttpClient httpClient)
  {
    _configuration = configuration;
    _httpClient = httpClient;
  }

  public async Task<string> GetAccessTokenAsync()
  {
    return await GetTokenAsync("https://graph.microsoft.com/.default");
  }

  public async Task<string> GetBotAccessTokenAsync()
  {
    return await GetTokenAsync("https://graph.microsoft.com/.default");
  }

  private async Task<string> GetTokenAsync(string scope)
  {
    var tenantId = _configuration["AzureAd:TenantId"];
    var clientId = _configuration["AzureAd:ClientId"];
    var clientSecret = _configuration["AzureAd:ClientSecret"];

    var requestBody = new Dictionary<string, string>
        {
            { "client_id",     clientId! },
            { "client_secret", clientSecret! },
            { "scope",         scope },
            { "grant_type",    "client_credentials" }
        };

    var response = await _httpClient.PostAsync(
        $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token",
        new FormUrlEncodedContent(requestBody)
    );

    var content = await response.Content.ReadAsStringAsync();
    response.EnsureSuccessStatusCode();

    var json = JsonDocument.Parse(content);
    return json.RootElement.GetProperty("access_token").GetString()!;
  }
}
