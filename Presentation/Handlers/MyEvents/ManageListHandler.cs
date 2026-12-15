using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.MyEvents;

[UsedImplicitly]
public class ManageListHandler(MyEventsView view, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "manage";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.ShowManageAsync(cb, ct);
        return BotState.ManageEvents;
    }
}