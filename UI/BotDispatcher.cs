using Application.Metrics;
using Application.Repositories;
using Infrastructure;
using Microsoft.Extensions.Logging;
using UI.Handlers.Wizard;

namespace UI;

public sealed class BotDispatcher(
    IEnumerable<ICallbackHandler> callbacks,
    WizardMessageHandler wizardMessages,
    StatsHandler stats,
    MetricsService metrics,
    BotStateMachine stateMachine,
    IBotPort bot,
    ILogger<BotDispatcher> logger,
    IUserRepository users)
{
    private readonly IReadOnlyList<ICallbackHandler> _callbacks = callbacks.ToList();

    public async Task DispatchAsync(IncomingUpdate update, CancellationToken ct = default)
    {
        try
        {
            if (update.Callback is { } cb)
            {
                await users.UpsertAsync(cb.UserId, cb.ChatId, ct);
                if (!stats.CanHandle(cb.Data))
                    await metrics.TrackActivityAsync(cb.UserId, ct);

                var handler = _callbacks.FirstOrDefault(h => h.CanHandle(cb.Data));
                if (handler is null)
                {
                    await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
                    return;
                }

                var nextState = await handler.HandleAsync(cb, ct);
                if (nextState is { } state)
                    stateMachine.TransitionTo(cb.UserId, state);
                return;
            }

            if (update.Message is { } msg)
            {
                await users.UpsertAsync(msg.UserId, msg.ChatId, ct);
                if (await stats.TryHandleCommandAsync(msg, ct))
                    return;

                await metrics.TrackActivityAsync(msg.UserId, ct);
                if (msg.Text is "/start" or "/menu")
                {
                    stateMachine.Reset(msg.UserId);
                    var notifyOn = await users.IsNotificationsEnabledAsync(msg.UserId, ct);
                    await bot.SendTextAsync(msg.ChatId, EventFormatter.HomeText, KogaKeyboards.HomeMenu(notifyOn), ct);
                    return;
                }

                if (stateMachine.GetState(msg.UserId) == BotState.Wizard)
                {
                    var nextState = await wizardMessages.HandleAsync(msg, ct);
                    if (nextState is { } state)
                        stateMachine.TransitionTo(msg.UserId, state);
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Ошибка обработки обновления");
            try
            {
                if (update.Callback is { } cb)
                    await bot.AnswerCallbackAsync(cb.CallbackId, "Произошла ошибка. Попробуй ещё раз.", true, ct);
                else if (update.Message is { } msg)
                    await bot.SendTextAsync(msg.ChatId, "⚠️ Произошла ошибка. Нажми /start.", ct: ct);
            }
            catch (Exception notifyEx)
            {
                logger.LogWarning(notifyEx, "Не удалось уведомить пользователя об ошибке");
            }
        }
    }
}
