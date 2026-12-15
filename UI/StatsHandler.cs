using System.Globalization;
using Application.Metrics;
using Infrastructure;
using Microsoft.Extensions.Options;

namespace UI;

public sealed class AdminOptions
{
    public HashSet<long> AdminIds { get; init; } = [];

    public bool IsAdmin(long userId) => AdminIds.Contains(userId);

    public static HashSet<long> ParseIds(string? raw) =>
        (raw ?? string.Empty)
        .Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries)
        .Select(part => long.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)
            ? (long?)id
            : null)
        .Where(id => id is > 0)
        .Select(id => id!.Value)
        .ToHashSet();
}

public static class StatsFormatter
{
    public static string PeriodTitle(MetricsPeriod period) => period switch
    {
        MetricsPeriod.Last7Days => "Последние 7 дней",
        MetricsPeriod.Last30Days => "Последние 30 дней",
        MetricsPeriod.AllTime => "Всё время",
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
    };

    public static string PeriodCode(MetricsPeriod period) => period switch
    {
        MetricsPeriod.Last7Days => "7",
        MetricsPeriod.Last30Days => "30",
        MetricsPeriod.AllTime => "all",
        _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
    };

    public static MetricsPeriod ParsePeriod(string? token) => token?.Trim().ToLowerInvariant() switch
    {
        "30" or "month" => MetricsPeriod.Last30Days,
        "all" or "все" or "всё" => MetricsPeriod.AllTime,
        _ => MetricsPeriod.Last7Days
    };

    public static string Format(MetricsSummary s)
    {
        var ci = CultureInfo.InvariantCulture;
        return
            $"📊 <b>Метрики КОГА</b> ({PeriodTitle(s.Period)})\n\n" +
            $"🎯 <b>Переходы в TG-группы («Пойду»)</b>\n" +
            $"• Уникальных участий (юзер × событие): <b>{s.UniqueJoinPairs}</b>\n" +
            $"• Уникальных пользователей перешли: <b>{s.UniqueJoinUsers}</b>\n" +
            $"• Всего переходов: <b>{s.TotalJoinClicks}</b>\n\n" +
            $"👥 <b>Пользователи</b>\n" +
            $"• Активных за период: <b>{s.ActiveUsers}</b>\n" +
            $"• Зашли ≥ 2 разных дня (МСК): <b>{s.ReturningUsers}</b> ({s.ReturningUsersPercent.ToString("F1", ci)}%)\n\n" +
            $"📝 <b>Мероприятия</b>\n" +
            $"• Создано за период: <b>{s.EventsCreated}</b>\n\n" +
            $"👀 <b>Анкеты в ленте</b>\n" +
            $"• Просмотрено анкет: <b>{s.CardsViewed}</b>\n" +
            $"• Сколько анкет в среднем пролистал один пользователь: <b>{s.AvgCardsPerActiveUser.ToString("F1", ci)}</b>\n" +
            $"• Реакции: 💜 {s.CardsLiked} · 👎 {s.CardsDisliked}";
    }

    public static BotKeyboard Keyboard(MetricsPeriod active) => BotKeyboard.Of(
        [
            PeriodButton(MetricsPeriod.Last7Days, "7 дней", active),
            PeriodButton(MetricsPeriod.Last30Days, "30 дней", active),
            PeriodButton(MetricsPeriod.AllTime, "Всё время", active)
        ],
        [
            BotButton.Cb("🔄 Обновить", $"stats:{PeriodCode(active)}"),
            BotButton.Cb("🏠 На главную", "menu")
        ]);

    private static BotButton PeriodButton(MetricsPeriod period, string label, MetricsPeriod active) =>
        BotButton.Cb(period == active ? $"✅ {label}" : label, $"stats:{PeriodCode(period)}");
}

public sealed class StatsHandler(
    MetricsService metrics,
    IOptions<AdminOptions> admins,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    private readonly AdminOptions _admins = admins.Value;

    public bool CanHandle(string data) => data.StartsWith("stats:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!_admins.IsAdmin(cb.UserId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            return null;
        }

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var period = StatsFormatter.ParsePeriod(cb.Data["stats:".Length..]);
        var summary = await metrics.GetSummaryAsync(period, ct);
        await screen.ReplaceAsync(cb, StatsFormatter.Format(summary), StatsFormatter.Keyboard(period), ct);
        return null;
    }

    public async Task<bool> TryHandleCommandAsync(IncomingMessage msg, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(msg.Text))
            return false;

        var trimmed = msg.Text.Trim();
        if (!trimmed.Equals("/stats", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("/stats ", StringComparison.OrdinalIgnoreCase))
            return false;

        if (!_admins.IsAdmin(msg.UserId))
            return false;

        var arg = trimmed.Length > "/stats".Length ? trimmed["/stats".Length..].Trim() : null;
        var period = StatsFormatter.ParsePeriod(arg);
        var summary = await metrics.GetSummaryAsync(period, ct);
        await bot.SendTextAsync(msg.ChatId, StatsFormatter.Format(summary), StatsFormatter.Keyboard(period), ct);
        return true;
    }
}
