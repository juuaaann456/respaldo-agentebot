using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using TeamsAutoJoin.Application.Interfaces;

namespace TeamsAutoJoin.Infrastructure.Services;

public class GraphUserService : IGraphUserService
{
  private readonly IGraphAuthService _authService;
  private readonly HttpClient _httpClient;

  public GraphUserService(IGraphAuthService authService, HttpClient httpClient)
  {
    _authService = authService;
    _httpClient = httpClient;
  }

  public async Task<string> GetUsersAsync()
  {
    // 🔹 Obtener token de acceso
    var token = await _authService.GetAccessTokenAsync();
    _httpClient.DefaultRequestHeaders.Authorization =
        new AuthenticationHeaderValue("Bearer", token);

    // 🔹 Llamada a Graph API para obtener usuarios
    var response = await _httpClient.GetAsync("https://graph.microsoft.com/v1.0/users");
    response.EnsureSuccessStatusCode();

    var usersJson = await response.Content.ReadAsStringAsync();

    // 🔹 Para depuración: ver qué usuarios devuelve Graph
    Console.WriteLine("=== Usuarios obtenidos de Graph ===");
    Console.WriteLine(usersJson);

    return usersJson;
  }
}
