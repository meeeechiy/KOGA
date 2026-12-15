using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class CancelWizardHandler(WizardEngine wizard, IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "cancel";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        wizard.Cancel(cb.UserId);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        await bot.SendTextAsync(cb.ChatId, "Отменено.",
            BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")], KogaKeyboards.ToHome), ct);
        return BotState.ManageEvents;
    }
}
