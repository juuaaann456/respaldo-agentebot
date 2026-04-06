using Microsoft.Playwright;
using System;
using System.IO;
using System.Threading.Tasks;

namespace TeamsAutoJoin.Infrastructure.Services
{
  public class BrowserMeetingService
  {
    private const string SessionFile = "session.json";

    private static IPlaywright? playwright;
    private static IBrowser? browser;
    private static IBrowserContext? context;

    private static bool initialized = false;

    private readonly AudioRecordingService _audioService;

    public BrowserMeetingService(AudioRecordingService audioService)
    {
      _audioService = audioService;
    }

    private async Task InitializeAsync()
    {
      if (initialized) return;

      playwright = await Playwright.CreateAsync();

      browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
      {
        Headless = false,
        Args = new[]
          {
                    "--use-fake-ui-for-media-stream",
                    "--disable-infobars",
                    "--disable-features=msWebOOUI,msTeamsDesktopProtocol",
                    "--disable-external-protocol-request"
                }
      });

      if (File.Exists(SessionFile))
      {
        Console.WriteLine("Usando sesión guardada...");
        context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
          StorageStatePath = SessionFile
        });
      }
      else
      {
        Console.WriteLine("Primera ejecución → iniciando sesión...");
        context = await browser.NewContextAsync();
        var loginPage = await context.NewPageAsync();

        await loginPage.GotoAsync("https://login.microsoftonline.com");

        await loginPage.FillAsync("input[type='email']", "bot@anitacrisanto0gmail.onmicrosoft.com");
        await loginPage.ClickAsync("input[type='submit']");

        await loginPage.FillAsync("input[type='password']", "Botprueba12");
        await loginPage.ClickAsync("input[type='submit']");

        await loginPage.WaitForTimeoutAsync(4000);
        try { await loginPage.ClickAsync("input[type='submit']"); } catch { }
        await loginPage.WaitForTimeoutAsync(4000);

        await context.StorageStateAsync(new BrowserContextStorageStateOptions
        {
          Path = SessionFile
        });

        Console.WriteLine("Sesión guardada correctamente.");
      }

      initialized = true;
    }

    public async Task JoinMeetingAsync(string meetingUrl)
    {
      await InitializeAsync();

      var page = await context.NewPageAsync();

      Console.WriteLine("Abriendo reunión...");
      await page.GotoAsync(meetingUrl + "&web=1");

      // ENTRAR A TEAMS WEB
      try { await page.ClickAsync("text=Continuar en este navegador", new() { Timeout = 5000 }); } catch { }
      try { await page.ClickAsync("text=Continue on this browser", new() { Timeout = 5000 }); } catch { }
      try { await page.ClickAsync("text=Join on the web instead", new() { Timeout = 5000 }); }
      catch { Console.WriteLine("No apareció selección de Teams."); }

      // ESPERAR CONTROLES
      try
      {
        await page.WaitForSelectorAsync("[data-tid='toggle-video']", new() { Timeout = 60000 });
      }
      catch
      {
        Console.WriteLine("⚠️ No se encontró el botón de cámara.");
      }

      // APAGAR CAMARA
      try
      {
        for (int i = 0; i < 5; i++)
        {
          var cameraButton = await page.QuerySelectorAsync("[data-tid='toggle-video']");
          var state = await cameraButton.GetAttributeAsync("aria-pressed");

          if (state == "true")
          {
            await cameraButton.ClickAsync();
            await page.WaitForTimeoutAsync(1000);
          }
          else break;
        }
        Console.WriteLine("📷 Cámara desactivada.");
      }
      catch { Console.WriteLine("No se pudo controlar la cámara."); }

      // APAGAR MICROFONO
      try
      {
        await page.ClickAsync("[data-tid='toggle-mute']");
        Console.WriteLine("🎤 Micrófono desactivado.");
      }
      catch { Console.WriteLine("No se pudo desactivar el micrófono."); }

      // ENTRAR A LA REUNION
      try
      {
        await page.ClickAsync("button:has-text('Join now')");
        Console.WriteLine("Bot unido a la reunión.");
      }
      catch
      {
        try
        {
          await page.ClickAsync("button:has-text('Unirse ahora')");
          Console.WriteLine("Bot unido a la reunión.");
        }
        catch
        {
          Console.WriteLine("No se encontró el botón Join.");
        }
      }

      // 🔴 AQUÍ SE ENTREGA EL CONTROL AL AUDIO SERVICE (CORRECTO)
      await _audioService.StartWhenMeetingIsReady(page);
    }
  }
}
