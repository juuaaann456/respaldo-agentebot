using Microsoft.Bot.Builder;
using Microsoft.Bot.Schema;
using Microsoft.Extensions.Logging;

namespace TeamsAutoJoin.Infrastructure.Bots;

public class TeamsBot : ActivityHandler
{
  private readonly ILogger<TeamsBot> _logger;

  public TeamsBot(ILogger<TeamsBot> logger)
  {
    _logger = logger;
  }

  protected override async Task OnMessageActivityAsync(
      ITurnContext<IMessageActivity> turnContext,
      CancellationToken cancellationToken)
  {
    _logger.LogInformation(">>> OnMessageActivityAsync ejecutado");
    var userMessage = turnContext.Activity.Text;
    await turnContext.SendActivityAsync(
        MessageFactory.Text($"Bot recibió: {userMessage}"),
        cancellationToken);
  }

  protected override async Task OnMembersAddedAsync(
      IList<ChannelAccount> membersAdded,
      ITurnContext<IConversationUpdateActivity> turnContext,
      CancellationToken cancellationToken)
  {
    _logger.LogInformation(">>> OnMembersAddedAsync ejecutado");
    foreach (var member in membersAdded)
    {
      if (member.Id != turnContext.Activity.Recipient.Id)
      {
        await turnContext.SendActivityAsync(
            MessageFactory.Text("Hola, soy el bot de reuniones."),
            cancellationToken);
      }
    }
  }
}
