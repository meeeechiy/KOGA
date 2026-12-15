using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

[UsedImplicitly]
public class SkipWizardStepHandler(
    WizardEngine wizard,
    WizardView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "skip";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        var outcome = await wizard.ProcessAsync(cb.UserId, new WizardInput(IsSkip: true), ct);
        return await view.HandleOutcomeAsync(cb.ChatId, outcome, ct);
    }
}