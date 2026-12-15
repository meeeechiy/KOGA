using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class OpenFavoritesHandler(DiscoveryView view, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "favs";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFavsAsync(cb, ct);
        return BotState.Favorites;
    }
}