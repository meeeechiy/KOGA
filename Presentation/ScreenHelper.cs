using Koga.Bot.Application;
using Koga.Bot.Domain;

namespace Koga.Bot.Presentation;

public class ScreenHelper(IBotPort bot)
{
    public async Task ReplaceAsync(IncomingCallback cb, string html, BotKeyboard? kb = null,
        CancellationToken ct = default)
    {
        if (cb.MessageHasPhoto)
        {
            await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
            await bot.SendTextAsync(cb.ChatId, html, kb, ct);
        }
        else
        {
            await bot.EditTextAsync(cb.ChatId, cb.MessageId, html, kb, ct);
        }
    }

    public Task SendEventAsync(long chatId, Event e, BotKeyboard kb, string extra = "",
        CancellationToken ct = default)
    {
        var text = EventFormatter.CardText(e, extra);
        return !string.IsNullOrEmpty(e.PhotoFileId)
            ? bot.SendPhotoAsync(chatId, e.PhotoFileId, text, kb, ct)
            : bot.SendTextAsync(chatId, text, kb, ct);
    }

    public async Task ShowEventAsync(IncomingCallback cb, Event e, BotKeyboard kb, string extra = "",
        CancellationToken ct = default)
    {
        var hasNewPhoto = !string.IsNullOrEmpty(e.PhotoFileId);
        var text = EventFormatter.CardText(e, extra);
        if (!cb.MessageHasPhoto && !hasNewPhoto)
        {
            await bot.EditTextAsync(cb.ChatId, cb.MessageId, text, kb, ct);
            return;
        }

        if (cb.MessageHasPhoto && hasNewPhoto)
        {
            await bot.EditPhotoAsync(cb.ChatId, cb.MessageId, e.PhotoFileId!, text, kb, ct);
            return;
        }

        await bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
        await SendEventAsync(cb.ChatId, e, kb, extra, ct);
    }
}