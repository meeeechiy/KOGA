using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

public class WizardMessageHandler(WizardEngine wizard, WizardView view)
{
    public async Task<BotState?> HandleAsync(IncomingMessage msg, CancellationToken ct = default)
    {
        var step = wizard.CurrentStep(msg.UserId);
        if (step is null || step.Key == WizardStepKey.Category) return null;

        var outcome = await wizard.ProcessAsync(
            msg.UserId, new WizardInput(msg.Text, msg.PhotoFileId, msg.HasPhoto), ct);
        return await view.HandleOutcomeAsync(msg.ChatId, outcome, ct);
    }
}