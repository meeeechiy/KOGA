using System.Globalization;
using System.Net;
using Application.Repositories;
using Domain.Entities;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}

public class NotificationOptions
{
    public int SendHour { get; set; } = 17;
    public int SendMinute { get; set; } = 0;
    public int UtcOffsetHours { get; set; } = 3;

    public static bool TryParseFromStrings(
        string? sendHourRaw,
        string? sendMinuteRaw,
        string? utcOffsetHoursRaw,
        out NotificationOptions options,
        out string? error)
    {
        if (!TryParseRange(sendHourRaw, 17, 0, 23, "NOTIFY_HOUR", out var sendHour, out error) ||
            !TryParseRange(sendMinuteRaw, 0, 0, 59, "NOTIFY_MINUTE", out var sendMinute, out error) ||
            !TryParseRange(utcOffsetHoursRaw, 3, -12, 14, "NOTIFY_UTC_OFFSET", out var utcOffsetHours, out error))
        {
            options = new NotificationOptions();
            return false;
        }

        options = new NotificationOptions
        {
            SendHour = sendHour,
            SendMinute = sendMinute,
            UtcOffsetHours = utcOffsetHours
        };
        error = null;
        return true;
    }

    private static bool TryParseRange(
        string? raw,
        int defaultValue,
        int min,
        int max,
        string envName,
        out int value,
        out string? error)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            value = defaultValue;
            error = null;
            return true;
        }

        if (!int.TryParse(raw.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ||
            value < min ||
            value > max)
        {
            error = $"Некорректное значение {envName}='{raw}'. Ожидается целое число от {min} до {max}.";
            return false;
        }

        error = null;
        return true;
    }
}

public sealed class DailyNotificationSender(
    IUserRepository users,
    IEventRepository events,
    IBotPort bot,
    IOptions<NotificationOptions> options,
    ILogger<DailyNotificationSender> logger)
{
    private readonly NotificationOptions _opts = options.Value;

    public async Task SendBatchAsync(DateOnly? date = null, CancellationToken ct = default)
    {
        var today = date ?? DateOnly.FromDateTime(
            DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(_opts.UtcOffsetHours)).DateTime);
        var kb = BotKeyboard.Of(
            [BotButton.Cb("🔎 Посмотреть в поиске", "find")],
            [BotButton.Cb("🔕 Отключить уведомления", "notify:off")]);

        foreach (var user in await users.GetDueForNotificationAsync(today, ct))
        {
            var unseen = await events.GetUnseenAsync(user.UserId, 3, ct);
            if (unseen.Count == 0) continue;

            try
            {
                await bot.SendTextAsync(user.ChatId, BuildHtml(unseen), kb, ct);
                await users.MarkNotifiedAsync(user.UserId, today, ct);
            }
            catch (BotBlockedByUserException)
            {
                await users.SetNotificationsAsync(user.UserId, false, ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Не удалось отправить уведомление {UserId}", user.UserId);
            }
        }
    }

    private static string BuildHtml(IReadOnlyList<Event> unseen) =>
        "👋 <b>Эй, хочешь посмотреть новые мероприятия?</b>\n" +
        "Появились события, которые ты ещё не видел:\n\n" +
        string.Join("\n", unseen.Select((ev, i) =>
            $"{i + 1}. {WebUtility.HtmlEncode(ev.Category.Emoji)} " +
            $"<b>{WebUtility.HtmlEncode(ev.Title.Value)}</b> — " +
            $"{WebUtility.HtmlEncode(ev.Category.Name)}"));
}

public class DailyNotificationService(
    DailyNotificationSender sender,
    IDatabaseInitializer db,
    IOptions<NotificationOptions> options,
    ILogger<DailyNotificationService> logger) : BackgroundService
{
    private readonly NotificationOptions _opts = options.Value;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await db.InitializeAsync(ct);
        var offset = TimeSpan.FromHours(_opts.UtcOffsetHours);
        var targetTime = new TimeOnly(_opts.SendHour, _opts.SendMinute);

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            var localNow = DateTimeOffset.UtcNow.ToOffset(offset);
            if (TimeOnly.FromDateTime(localNow.DateTime) < targetTime)
                continue;

            try
            {
                await sender.SendBatchAsync(DateOnly.FromDateTime(localNow.DateTime), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Ошибка рассылки уведомлений");
            }
        }
    }
}
