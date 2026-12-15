using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Discovery;

[UsedImplicitly]
public class OpenCategoriesHandler(
    IStateStore states,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "find";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await screen.ReplaceAsync(cb, EventFormatter.CategoriesText,
            KogaKeyboards.CategoryPicker(states.GetOrCreate(cb.UserId).ChosenCategories), ct);
        return BotState.CategoryPicker;
    }
}