using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

[UsedImplicitly]
public class StartCreateHandler(WizardEngine wizard, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "new";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        var step = wizard.StartCreate(cb.UserId);
        await bot.SendTextAsync(cb.ChatId, step.PromptHtml, KogaKeyboards.WizardStep(step, false), ct);
        return BotState.Wizard;
    }
}