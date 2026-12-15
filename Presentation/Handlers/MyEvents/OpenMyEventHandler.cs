using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.MyEvents;

[UsedImplicitly]
public class OpenMyEventHandler(
    MyEventsView view,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("my:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("my:", out var myId)) return null;

        var ev = await view.TryGetOwnedOrManageAsync(cb, myId, ct);
        if (ev is null) return BotState.ManageEvents;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await screen.ShowEventAsync(cb, ev, KogaKeyboards.Owner(ev), EventFormatter.OwnerExtra(ev), ct);
        return BotState.ManageEvents;
    }
}