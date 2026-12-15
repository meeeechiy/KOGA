using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class JoinFromFavHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("join:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("join:", out var joinId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var ev = await discovery.GetEventAsync(joinId, ct);
        if (ev is null)
        {
            await view.RenderFavsAsync(cb, ct);
            return BotState.Favorites;
        }

        await view.RenderJoinAsync(cb, ev, true, ct);
        return BotState.Favorites;
    }
}