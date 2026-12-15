using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class OpenFavoriteEventHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("fav:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("fav:", out var favId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var ev = await discovery.GetEventAsync(favId, ct);
        if (ev is null)
        {
            await view.RenderFavsAsync(cb, ct);
            return BotState.Favorites;
        }

        await screen.ShowEventAsync(cb, ev,
            BotKeyboard.Of(
                [BotButton.Cb("🙌 Пойду", $"join:{ev.Id}")],
                [BotButton.Cb("👎 Не интересно", $"unfav:{ev.Id}")],
                [BotButton.Cb("‹ Назад в избранное", "favs")]),
            ct: ct);
        return BotState.Favorites;
    }
}