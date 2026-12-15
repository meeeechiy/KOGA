using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class VoteFeedHandler(
    FeedService feed,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data is "dis" or "like";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFeedAsync(cb, await feed.VoteAsync(cb.UserId, cb.Data == "like", ct), ct);
        return BotState.Feed;
    }
}
