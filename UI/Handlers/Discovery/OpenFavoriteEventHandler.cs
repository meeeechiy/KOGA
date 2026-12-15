using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class OpenFavoriteEventHandler(
    FavoritesService favorites,
    DiscoveryView view,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("fav:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("fav:", out var favId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var res = await favorites.GetFavoriteAsync(cb.UserId, favId, ct);
        if (res.IsFailure)
        {
            await view.RenderFavsAsync(cb, ct);
            return BotState.Favorites;
        }

        await screen.ShowEventAsync(cb, res.Value,
            BotKeyboard.Of(
                [BotButton.Cb("🙌 Пойду", $"join:{res.Value.Id}")],
                [BotButton.Cb("👎 Не интересно", $"unfav:{res.Value.Id}")],
                [BotButton.Cb("‹ Назад в избранное", "favs")]),
            ct: ct);
        return BotState.Favorites;
    }
}
