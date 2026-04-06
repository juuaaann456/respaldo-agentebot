using Microsoft.Playwright;
using System;
using System.Threading.Tasks;

public class BotLoginHelper
{
  public static async Task LoginBotAsync()
  {
    var playwright = await Playwright.CreateAsync();

    var context = await playwright.Chromium.LaunchPersistentContextAsync(
        "teams-profile",
        new BrowserTypeLaunchPersistentContextOptions
        {
          Headless = false
        });

    var page = await context.NewPageAsync();

    await page.GotoAsync("https://teams.microsoft.com");

    Console.WriteLine("Inicia sesión con la cuenta del bot en Teams...");
    Console.WriteLine("Después presiona ENTER aquí.");

    Console.ReadLine();
  }
}
