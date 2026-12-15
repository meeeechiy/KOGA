using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class OpenFavoritesHandler(DiscoveryView view, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "favs";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFavsAsync(cb, ct);
        return BotState.Favorites;
    }
}
