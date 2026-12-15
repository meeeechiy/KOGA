using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class StartFeedHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "go";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        var res = await discovery.StartFeedAsync(cb.UserId, ct);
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