using Application.Metrics;
using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class JoinCurrentHandler(
    FeedService feed,
    MetricsService metrics,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "joinc";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var ev = await feed.GetCurrentForJoinAsync(cb.UserId, ct);
        if (ev is null)
        {
            await view.RenderFeedAsync(cb, await feed.CurrentAsync(cb.UserId, ct), ct);
            return BotState.Feed;
        }

        await metrics.TrackJoinClickAsync(cb.UserId, ev.Id, "feed", ct);
        await view.RenderJoinAsync(cb, ev, false, ct);
        return BotState.Feed;
    }
}
