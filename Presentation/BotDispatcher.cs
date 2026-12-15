using Koga.Bot.Application;
using Koga.Bot.Domain;
using Koga.Bot.Presentation.Handlers.Wizard;
using Microsoft.Extensions.Logging;

namespace Koga.Bot.Presentation;

public class BotDispatcher(
    IEnumerable<ICallbackHandler> callbacks,
    WizardMessageHandler wizardMessages,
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
                if (msg.Text is "/start" or "/menu")
                {
                    stateMachine.TransitionTo(msg.UserId, BotState.MainMenu);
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