namespace Infrastructure;

public interface IBotPort
{
    Task SendTextAsync(long chatId, string html, BotKeyboard? kb = null, CancellationToken ct = default);

    Task SendPhotoAsync(long chatId, string fileId, string captionHtml, BotKeyboard? kb = null,
        CancellationToken ct = default);

    Task EditTextAsync(long chatId, int messageId, string html, BotKeyboard? kb = null, CancellationToken ct = default);
    Task EditMarkupAsync(long chatId, int messageId, BotKeyboard? kb = null, CancellationToken ct = default);
    Task SafeDeleteAsync(long chatId, int messageId, CancellationToken ct = default);

    Task AnswerCallbackAsync(string callbackId, string? text = null, bool alert = false,
        CancellationToken ct = default);

    Task EditPhotoAsync(long chatId, int messageId, string fileId, string captionHtml, BotKeyboard? kb = null,
        CancellationToken ct = default);
}

public record BotButton(string Text, string? CallbackData = null, string? Url = null)
{
    public static BotButton Cb(string text, string data) => new(text, CallbackData: data);
    public static BotButton Link(string text, string url) => new(text, Url: url);
}

public record BotKeyboard(IReadOnlyList<IReadOnlyList<BotButton>> Rows)
{
    public static BotKeyboard Of(params IReadOnlyList<BotButton>?[] rows) =>
        new(rows.Where(r => r is { Count: > 0 }).Cast<IReadOnlyList<BotButton>>().ToList());
}

public record IncomingMessage(
    long ChatId,
    long UserId,
    int MessageId,
    string? Text,
    string? PhotoFileId,
    bool HasPhoto);

public record IncomingCallback(
    string CallbackId,
    long ChatId,
    long UserId,
    int MessageId,
    bool MessageHasPhoto,
    string Data);

public record IncomingUpdate(IncomingMessage? Message, IncomingCallback? Callback);

public class BotBlockedByUserException(string message, Exception inner) : Exception(message, inner);