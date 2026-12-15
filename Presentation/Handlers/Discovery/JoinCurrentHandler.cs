using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class JoinCurrentHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "joinc";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var ev = await discovery.GetCurrentForJoinAsync(cb.UserId, ct);
        if (ev is null)
        {
            await view.RenderFeedAsync(cb, await discovery.CurrentAsync(cb.UserId, ct), ct);
            return BotState.Feed;
        }

        await view.RenderJoinAsync(cb, ev, false, ct);
        return BotState.Feed;
    }
}