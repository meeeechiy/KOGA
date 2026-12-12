using System.Net;
using Application;
using Application.Repositories;
using Domain.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot.Exceptions;

namespace Infrastructure;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken ct = default);
}

public class DailyNotificationService(
    IServiceScopeFactory scopes,
    IDatabaseInitializer db,
    IBotPort bot,
    ILogger<DailyNotificationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await db.InitializeAsync(ct);
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            if (DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).Hour < 17)
                continue;
            try
            {
                await SendBatchAsync(ct);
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

    private async Task SendBatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var events = scope.ServiceProvider.GetRequiredService<IEventRepository>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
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
            catch (ApiRequestException ex) when (ex.ErrorCode == 403)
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