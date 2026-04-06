using Microsoft.Bot.Builder;
using Microsoft.Bot.Builder.Integration.AspNet.Core;
using Microsoft.Bot.Connector.Authentication;
using Microsoft.Extensions.Logging;

namespace TeamsAutoJoin.Infrastructure.Bots;

public class AdapterWithErrorHandler : CloudAdapter
{
  public AdapterWithErrorHandler(
      BotFrameworkAuthentication auth,
      ILogger<CloudAdapter> logger)
      : base(auth, logger)
  {
    OnTurnError = async (turnContext, exception) =>
    {
      logger.LogError(exception, "ERROR EN EL BOT: {Message}", exception.Message);
      await turnContext.SendActivityAsync(
              MessageFactory.Text($"Error interno: {exception.Message}"));
    };
  }
}
