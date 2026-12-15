using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class UndoDislikeHandler(
    FeedService feed,
    DiscoveryView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "undo";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, "Возвращаем прошлую карточку", ct: ct);
        await view.RenderFeedAsync(cb, await feed.UndoDislikeAsync(cb.UserId, ct), ct);
        return BotState.Feed;
    }
}
