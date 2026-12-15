using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class OpenCategoriesHandler(
    FeedService feed,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "find";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await screen.ReplaceAsync(cb, EventFormatter.CategoriesText,
            KogaKeyboards.CategoryPicker(feed.GetChosenCategories(cb.UserId)), ct);
        return BotState.CategoryPicker;
    }
}
