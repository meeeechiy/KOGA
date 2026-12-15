using Application.Services;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class ToggleCategoryHandler(FeedService feed, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("cat:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseInt("cat:", out var idx)) return null;

        var chosen = feed.ToggleCategory(cb.UserId, idx);
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, KogaKeyboards.CategoryPicker(chosen), ct);
        return BotState.CategoryPicker;
    }
}
