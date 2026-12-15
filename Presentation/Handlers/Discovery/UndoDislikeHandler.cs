using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class UndoDislikeHandler(
    DiscoveryService discovery,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "undo";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, "Возвращаем прошлую карточку", ct: ct);
        await view.RenderFeedAsync(cb, await discovery.UndoDislikeAsync(cb.UserId, ct), ct);
        return BotState.Feed;
    }
}
