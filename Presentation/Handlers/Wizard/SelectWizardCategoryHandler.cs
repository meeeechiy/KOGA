using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

[UsedImplicitly]
public class SelectWizardCategoryHandler(
    WizardEngine wizard,
    WizardView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("ccat:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseInt("ccat:", out var catIdx)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        var outcome = await wizard.ProcessAsync(cb.UserId, new WizardInput(CategoryIndex: catIdx), ct);
        return await view.HandleOutcomeAsync(cb.ChatId, outcome, ct);
    }
}