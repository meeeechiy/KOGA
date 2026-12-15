using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class StartFeedHandler(
    FeedService feed,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "go";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        var res = await feed.StartFeedAsync(cb.UserId, ct);
        if (res.IsFailure)
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, res.Error!.Message, true, ct);
            return null;
        }

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFeedAsync(cb, res.Value, ct);
        return BotState.Feed;
    }
}
