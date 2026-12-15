using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class SkipWizardStepHandler(
    WizardEngine wizard,
    WizardView view,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "skip";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        var outcome = await wizard.ProcessAsync(cb.UserId, new WizardInput.Skip(), ct);
        return await view.HandleOutcomeAsync(cb.ChatId, outcome, ct);
    }
}
