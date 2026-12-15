using Application.Repositories;
using Infrastructure;

namespace UI.Handlers.Menu;

public sealed class ToggleNotifyHandler(
    IUserRepository users,
    IBotPort bot) : ICallbackHandler
{
    public bool CanHandle(string data) => data is "menu:notify" or "notify:on" or "notify:off";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (cb.Data == "menu:notify")
        {
            var next = !await users.IsNotificationsEnabledAsync(cb.UserId, ct);
            await users.SetNotificationsAsync(cb.UserId, next, ct);
            await bot.AnswerCallbackAsync(cb.CallbackId,
                next ? "Уведомления включены (17:00 МСК)" : "Уведомления отключены", ct: ct);
            await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, KogaKeyboards.HomeMenu(next), ct);
            return null;
        }

        var enabled = cb.Data == "notify:on";
        await users.SetNotificationsAsync(cb.UserId, enabled, ct);
        await bot.AnswerCallbackAsync(cb.CallbackId,
            enabled ? "Уведомления включены" : "Уведомления отключены", ct: ct);
        await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, BotKeyboard.Of(
            [BotButton.Cb("🔎 Посмотреть в поиске", "find")],
            [
                enabled
                    ? BotButton.Cb("🔕 Отключить уведомления", "notify:off")
                    : BotButton.Cb("🔔 Включить уведомления", "notify:on")
            ]), ct);
        return null;
    }
}
