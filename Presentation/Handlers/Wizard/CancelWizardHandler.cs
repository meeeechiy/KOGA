using JetBrains.Annotations;
using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

[UsedImplicitly]
public class CancelWizardHandler(IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "cancel";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        await bot.SendTextAsync(cb.ChatId, "Отменено.",
            BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")], KogaKeyboards.ToHome), ct);
        return BotState.ManageEvents; // автомат сам сбросит session. Wizard = null
    }
}