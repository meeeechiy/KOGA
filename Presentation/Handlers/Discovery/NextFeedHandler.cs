using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class NextFeedHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "next";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await view.RenderFeedAsync(cb, await discovery.NextAsync(cb.UserId, ct), ct);
        return BotState.Feed;
    }
}