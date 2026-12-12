using Application;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;

namespace Infrastructure;

public class BotOptions
{
    public string Token { get; set; } = string.Empty;
}

public class TelegramBotPort(ITelegramBotClient client, ILogger<TelegramBotPort> logger) : IBotPort
{
    public async Task SendTextAsync(long chatId, string html, BotKeyboard? kb = null, CancellationToken ct = default)
    {
        try
        {
            await client.SendMessage(chatId, html, ParseMode.Html, replyMarkup: ToMarkup(kb), cancellationToken: ct);
        }
        catch (ApiRequestException ex) when (ex.ErrorCode == 403)
        {
            throw new BotBlockedByUserException("User blocked the bot", ex);
        }
    }

    public Task SendPhotoAsync(long chatId, string fileId, string captionHtml, BotKeyboard? kb = null, CancellationToken ct = default) =>
        client.SendPhoto(chatId, InputFile.FromFileId(fileId), caption: captionHtml, parseMode: ParseMode.Html, replyMarkup: ToMarkup(kb), cancellationToken: ct);

    public Task EditTextAsync(long chatId, int messageId, string html, BotKeyboard? kb = null, CancellationToken ct = default) =>
        SafeCall(() => client.EditMessageText(chatId, messageId, html, ParseMode.Html, replyMarkup: ToMarkup(kb), cancellationToken: ct), "EditText");

    public Task EditMarkupAsync(long chatId, int messageId, BotKeyboard? kb = null, CancellationToken ct = default) =>
        SafeCall(() => client.EditMessageReplyMarkup(chatId, messageId, ToMarkup(kb), cancellationToken: ct), "EditMarkup");

    public Task SafeDeleteAsync(long chatId, int messageId, CancellationToken ct = default) =>
        SafeCall(() => client.DeleteMessage(chatId, messageId, cancellationToken: ct), "DeleteMessage");

    public Task AnswerCallbackAsync(string callbackId, string? text = null, bool alert = false, CancellationToken ct = default) =>
        client.AnswerCallbackQuery(callbackId, text, alert, cancellationToken: ct);

    public Task EditPhotoAsync(long chatId, int messageId, string fileId, string captionHtml, BotKeyboard? kb = null, CancellationToken ct = default) =>
        SafeCall(() => client.EditMessageMedia(chatId, messageId,
            new InputMediaPhoto(InputFile.FromFileId(fileId)) { Caption = captionHtml, ParseMode = ParseMode.Html },
            replyMarkup: ToMarkup(kb), cancellationToken: ct), "EditPhoto");

    private async Task SafeCall(Func<Task> call, string name)
    {
        try { await call(); }
        catch (ApiRequestException ex) { logger.LogDebug(ex, "{Name} ignored", name); }
    }

    private static InlineKeyboardMarkup? ToMarkup(BotKeyboard? kb) =>
        kb?.Rows is { Count: > 0 } rows
            ? new(rows.Select(r => r.Select(b => b.Url is { } u
                ? InlineKeyboardButton.WithUrl(b.Text, u)
                : InlineKeyboardButton.WithCallbackData(b.Text, b.CallbackData ?? ""))))
            : null;
}