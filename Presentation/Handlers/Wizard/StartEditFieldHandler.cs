using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

[UsedImplicitly]
public class StartEditFieldHandler(WizardEngine wizard, IBotPort bot) : ICallbackHandler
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
        await bot.SendTextAsync(cb.ChatId, start.Value.PromptHtml,
            KogaKeyboards.WizardStep(start.Value, true), ct);
        return BotState.Wizard;
    }
}
