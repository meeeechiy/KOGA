using Application.Services;
using Infrastructure;

namespace UI.Handlers.MyEvents;

public sealed class DeleteEventHandler(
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
