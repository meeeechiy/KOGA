using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class StartEditFieldHandler(WizardEngine wizard, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("ef:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var parts = cb.Data.Split(':');
        if (parts.Length != 3 ||
            !long.TryParse(parts[1], out var eid) ||
            !Enum.TryParse<WizardStepKey>(parts[2], true, out var key))
            return null;

        var start = await wizard.StartEditAsync(cb.UserId, eid, key, ct);
        if (!start.IsSuccess) return null;

        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        await bot.SendTextAsync(cb.ChatId, WizardStepPresenter.PromptHtml(start.Value.Key),
            KogaKeyboards.WizardStep(start.Value, true), ct);
        return BotState.Wizard;
    }
}
