using Infrastructure;

namespace UI.Handlers.MyEvents;

public sealed class ManageListHandler(MyEventsView view, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "manage";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.ShowManageAsync(cb, ct);
        return BotState.ManageEvents;
    }
}
