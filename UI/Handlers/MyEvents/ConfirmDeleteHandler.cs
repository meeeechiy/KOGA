using Infrastructure;

namespace UI.Handlers.MyEvents;

public sealed class ConfirmDeleteHandler(
    MyEventsView view,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("del:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("del:", out var delId)) return null;

        var ev = await view.TryGetOwnedOrManageAsync(cb, delId, ct);
        if (ev is null) return BotState.ManageEvents;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await screen.ReplaceAsync(cb, $"Удалить мероприятие «{EventFormatter.Esc(ev.Title.Value)}»?",
            BotKeyboard.Of([
                BotButton.Cb("Да, удалить", $"delok:{ev.Id}"),
                BotButton.Cb("Отмена", $"my:{ev.Id}")
            ]), ct);
        return BotState.ManageEvents;
    }
}
