using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.MyEvents;

[UsedImplicitly]
public class DeleteEventHandler(
    EventService events,
    MyEventsView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("delok:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("delok:", out var delOkId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, "Удалено", ct: ct);
        await events.DeleteOwnedAsync(cb.UserId, delOkId, ct);
        await view.ShowManageAsync(cb, ct);
        return BotState.ManageEvents;
    }
}