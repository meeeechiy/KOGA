using Application;
using Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;

namespace UI;

public class TelegramBotHostedService(
    ITelegramBotClient client,
    IServiceScopeFactory scopes,
    IDatabaseInitializer db,
    ILogger<TelegramBotHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await db.InitializeAsync(ct);

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await client.DeleteWebhook(dropPendingUpdates: true, cancellationToken: ct);
                break;
            }
            catch (Exception ex) when (ex is RequestException or HttpRequestException)
            {
                logger.LogError(ex, "Нет связи с api.telegram.org.");
                await Task.Delay(TimeSpan.FromSeconds(10), ct);
            }
        }

        logger.LogInformation("КОГА-бот запущен.");
        await client.ReceiveAsync(
            OnUpdateAsync,
            (_, ex, _) =>
            {
                logger.LogError(ex, "Polling error");
                return Task.CompletedTask;
            },
            new ReceiverOptions(), ct);
    }

    private async Task OnUpdateAsync(ITelegramBotClient _, Update update, CancellationToken ct)
    {
        if (MapUpdate(update) is not { } mapped) return;

        await using var scope = scopes.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<BotDispatcher>().DispatchAsync(mapped, ct);
    }

    private static IncomingUpdate? MapUpdate(Update update) => update switch
    {
        { CallbackQuery: { Message: { } m, Data: { } d, Id: var id, From.Id: var uid } } =>
            new(null, new IncomingCallback(id, m.Chat.Id, uid, m.Id, m.Photo is { Length: > 0 }, d)),
        { Message: { From: { } f } m } =>
            new(new IncomingMessage(m.Chat.Id, f.Id, m.Id, m.Text,
                m.Photo is { Length: > 0 } p ? p[^1].FileId : null,
                m.Photo is { Length: > 0 }), null),
        _ => null
    };
}