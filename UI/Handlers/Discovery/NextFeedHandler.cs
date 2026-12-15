using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class NextFeedHandler(
    FeedService feed,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "next";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFeedAsync(cb, await feed.NextAsync(cb.UserId, ct), ct);
        return BotState.Feed;
    }
}
