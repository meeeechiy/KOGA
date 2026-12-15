using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class VoteFeedHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data is "dis" or "like";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFeedAsync(cb, await discovery.VoteAsync(cb.UserId, cb.Data == "like", ct), ct);
        return BotState.Feed;
    }
}