using JetBrains.Annotations;
using Koga.Bot.Application;
using Koga.Bot.Domain;

namespace Koga.Bot.Presentation.Handlers.MenuAndNotify;

[UsedImplicitly]
public class ToggleNotifyHandler(
    IUserRepository users,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data is "menu:notify" or "distribution:notify";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        var next = !await users.IsNotificationsEnabledAsync(cb.UserId, ct);
        await users.SetNotificationsAsync(cb.UserId, next, ct);
        await bot.AnswerCallbackAsync(cb.CallbackId,
            next ? "Уведомления включены (17:00 МСК)" : "Уведомления отключены", ct: ct);

        var kb = cb.Data == "menu:notify"
            ? KogaKeyboards.HomeMenu(next)
            : BotKeyboard.Of(
                [BotButton.Cb("🔎 Посмотреть в поиске", "find")],
                [BotButton.Cb(next ? "🔕 Отключить уведомления" : "🔔 Включить уведомления", "distribution:notify")]);

        await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, kb, ct);
        return null; // состояние не меняется
    }
}