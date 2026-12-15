using Application.Metrics;
using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class JoinFromFavHandler(
    FavoritesService favorites,
    MetricsService metrics,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("join:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("join:", out var joinId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var res = await favorites.GetFavoriteAsync(cb.UserId, joinId, ct);
        if (res.IsFailure)
        {
            await view.RenderFavsAsync(cb, ct);
            return BotState.Favorites;
        }

        await metrics.TrackJoinClickAsync(cb.UserId, res.Value.Id, "favorites", ct);
        await view.RenderJoinAsync(cb, res.Value, true, ct);
        return BotState.Favorites;
    }
}
