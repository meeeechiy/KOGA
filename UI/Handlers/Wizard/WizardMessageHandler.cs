using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class WizardMessageHandler(WizardEngine wizard, WizardView view)
{
    public async Task<BotState?> HandleAsync(IncomingMessage msg, CancellationToken ct = default)
    {
        var step = wizard.CurrentStep(msg.UserId);
        if (step is null || step.InputKind == WizardInputKind.Choice) return null;

        WizardInput input = msg.HasPhoto
            ? new WizardInput.Photo(msg.PhotoFileId)
            : new WizardInput.Text(msg.Text);

        var outcome = await wizard.ProcessAsync(msg.UserId, input, ct);
        return await view.HandleOutcomeAsync(msg.ChatId, outcome, ct);
    }
}
