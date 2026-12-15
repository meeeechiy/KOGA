using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class RemoveFavoriteHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("unfav:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("unfav:", out var unfavId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, "Убрано из избранного", ct: ct);
        await discovery.UnfavoriteAsync(cb.UserId, unfavId, ct);
        await view.RenderFavsAsync(cb, ct);
        return BotState.Favorites;
    }
}