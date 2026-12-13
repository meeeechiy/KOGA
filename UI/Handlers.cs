using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Application.Sessions;
using Application.Wizard;
using Domain.Entities;
using Infrastructure;
using Microsoft.Extensions.Logging;

namespace UI;

public interface ICallbackHandler
{
    bool CanHandle(string data);
    Task HandleAsync(IncomingCallback cb, CancellationToken ct = default);
}

public sealed class ScreenHelper(IBotPort bot)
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
        CancellationToken ct = default) =>
        !string.IsNullOrEmpty(e.PhotoFileId)
            ? bot.SendPhotoAsync(chatId, e.PhotoFileId, EventFormatter.CardText(e, extra), kb, ct)
            : bot.SendTextAsync(chatId, EventFormatter.CardText(e, extra), kb, ct);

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

public sealed class MenuHandler(
    IUserRepository users,
    IStateStore states,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) =>
        data is "menu" or "menu:notify" or "notify:on" or "notify:off";

    public async Task HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        switch (cb.Data)
        {
            case "menu":
                await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
                states.ClearAll(cb.UserId);
                var notifyOn = await users.IsNotificationsEnabledAsync(cb.UserId, ct);
                await screen.ReplaceAsync(cb, EventFormatter.HomeText, KogaKeyboards.HomeMenu(notifyOn), ct);
                break;

            case "menu:notify":
                var next = !await users.IsNotificationsEnabledAsync(cb.UserId, ct);
                await users.SetNotificationsAsync(cb.UserId, next, ct);
                await bot.AnswerCallbackAsync(cb.CallbackId,
                    next ? "Уведомления включены (17:00 МСК)" : "Уведомления отключены", ct: ct);
                await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, KogaKeyboards.HomeMenu(next), ct);
                break;

            case "notify:on" or "notify:off":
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
                break;
        }
    }
}

public sealed class MyEventsHandler(
    EventService events,
    IStateStore states,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) =>
        data == "manage" || data.StartsWith("my:") || data.StartsWith("del:") || data.StartsWith("delok:");

    public async Task HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (cb.Data == "manage")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            states.GetOrCreate(cb.UserId).ClearWizard();
            await ShowManageAsync(cb, ct);
            return;
        }

        if (cb.Data.StartsWith("my:") && long.TryParse(cb.Data.AsSpan(3), out var myId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            states.GetOrCreate(cb.UserId).ClearWizard();
            var res = await events.GetOwnedAsync(cb.UserId, myId, ct);
            if (res.IsFailure)
            {
                await ShowManageAsync(cb, ct);
                return;
            }

            await screen.ShowEventAsync(cb, res.Value, KogaKeyboards.Owner(res.Value),
                EventFormatter.OwnerExtra(res.Value), ct);
            return;
        }

        if (cb.Data.StartsWith("del:") && long.TryParse(cb.Data.AsSpan(4), out var delId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var res = await events.GetOwnedAsync(cb.UserId, delId, ct);
            if (res.IsFailure)
            {
                await ShowManageAsync(cb, ct);
                return;
            }

            await screen.ReplaceAsync(cb, $"Удалить мероприятие «{EventFormatter.Esc(res.Value.Title.Value)}»?",
                BotKeyboard.Of([
                    BotButton.Cb("Да, удалить", $"delok:{res.Value.Id}"),
                    BotButton.Cb("Отмена", $"my:{res.Value.Id}")
                ]), ct);
            return;
        }

        if (cb.Data.StartsWith("delok:") && long.TryParse(cb.Data.AsSpan(6), out var delOkId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, "Удалено", ct: ct);
            await events.DeleteOwnedAsync(cb.UserId, delOkId, ct);
            await ShowManageAsync(cb, ct);
        }
    }

    private async Task ShowManageAsync(IncomingCallback cb, CancellationToken ct)
    {
        var list = await events.GetMyEventsAsync(cb.UserId, ct);
        var text = "<b>Мои мероприятия</b>\nЗдесь можно создавать события и управлять уже опубликованными." +
                   (list.Count == 0 ? "\n\n🗓️ У тебя пока нет созданных мероприятий." : string.Empty);
        await screen.ReplaceAsync(cb, text, KogaKeyboards.ManageList(list), ct);
    }
}

public sealed class WizardHandler : ICallbackHandler
{
    private readonly WizardEngine _wizard;
    private readonly EventService _events;
    private readonly IBotPort _bot;
    private readonly ScreenHelper _screen;

    public WizardHandler(WizardEngine wizard, EventService events, IBotPort bot,
        ScreenHelper screen)
    {
        _wizard = wizard;
        _events = events;
        _bot = bot;
        _screen = screen;
    }

    public bool CanHandle(string data) =>
        data is "new" or "cancel" or "skip" || data.StartsWith("edit:") || data.StartsWith("ef:") ||
        data.StartsWith("ccat:");

    public async Task HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (cb.Data == "new")
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await _bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
            var step = _wizard.StartCreate(cb.UserId);
            await _bot.SendTextAsync(cb.ChatId, WizardStepPresenter.PromptHtml(step.Key),
                KogaKeyboards.WizardStep(step, false), ct);
            return;
        }

        if (cb.Data.StartsWith("edit:") && long.TryParse(cb.Data.AsSpan(5), out var editId))
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var owned = await _events.GetOwnedAsync(cb.UserId, editId, ct);
            if (owned.IsFailure) return;
            var rows = _wizard.OrderedSteps
                .Select(s => (IReadOnlyList<BotButton>)
                [
                    BotButton.Cb(WizardStepPresenter.DisplayName(s.Key),
                        $"ef:{editId}:{s.Key.ToString().ToLowerInvariant()}")
                ])
                .Append([BotButton.Cb("‹ Назад", $"my:{editId}")])
                .ToList();
            await _screen.ReplaceAsync(cb, "Что изменить?", new BotKeyboard(rows), ct);
            return;
        }

        if (cb.Data.StartsWith("ef:"))
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var parts = cb.Data.Split(':');
            if (parts.Length == 3 && long.TryParse(parts[1], out var eid) &&
                Enum.TryParse<WizardStepKey>(parts[2], true, out var key))
            {
                var start = await _wizard.StartEditAsync(cb.UserId, eid, key, ct);
                if (start.IsSuccess)
                {
                    await _bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
                    await _bot.SendTextAsync(cb.ChatId, WizardStepPresenter.PromptHtml(start.Value.Key),
                        KogaKeyboards.WizardStep(start.Value, true), ct);
                }
            }

            return;
        }

        if (cb.Data == "cancel")
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            _wizard.Cancel(cb.UserId);
            await _bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
            await _bot.SendTextAsync(cb.ChatId, "Отменено.",
                BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")], KogaKeyboards.ToHome), ct);
            return;
        }

        if (cb.Data == "skip")
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await _bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
            await HandleOutcomeAsync(cb.ChatId,
                await _wizard.ProcessAsync(cb.UserId, new WizardInput.Skip(), ct), ct);
            return;
        }

        if (cb.Data.StartsWith("ccat:") && int.TryParse(cb.Data.AsSpan(5), out var catIdx))
        {
            await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await _bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, ct);
            await HandleOutcomeAsync(cb.ChatId,
                await _wizard.ProcessAsync(cb.UserId, new WizardInput.Choice(catIdx), ct), ct);
        }
    }

    public async Task<bool> TryHandleMessageAsync(IncomingMessage msg, CancellationToken ct = default)
    {
        var step = _wizard.CurrentStep(msg.UserId);
        if (step is null) return false;
        if (step.InputKind == WizardInputKind.Choice) return true;

        WizardInput input = msg.HasPhoto
            ? new WizardInput.Photo(msg.PhotoFileId)
            : new WizardInput.Text(msg.Text);

        var outcome = await _wizard.ProcessAsync(msg.UserId, input, ct);
        await HandleOutcomeAsync(msg.ChatId, outcome, ct);
        return true;
    }

    private async Task HandleOutcomeAsync(long chatId, WizardOutcome outcome, CancellationToken ct)
    {
        switch (outcome)
        {
            case WizardOutcome.ValidationFailed(var error):
                await _bot.SendTextAsync(chatId, error.Message, ct: ct);
                break;
            case WizardOutcome.NextStep(var nextStep):
                await _bot.SendTextAsync(chatId, WizardStepPresenter.PromptHtml(nextStep.Key),
                    KogaKeyboards.WizardStep(nextStep, false), ct);
                break;
            case WizardOutcome.Created:
                await _bot.SendTextAsync(chatId,
                    "✅ <b>Мероприятие создано!</b>\nАнкета появится в поиске по выбранной категории.",
                    BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")],
                        [BotButton.Cb("🔎 Посмотреть в поиске", "find")], KogaKeyboards.ToHome), ct);
                break;
            case WizardOutcome.Updated(var updatedEvent):
                await _bot.SendTextAsync(chatId, "✅ Изменения сохранены!", ct: ct);
                await _screen.SendEventAsync(chatId, updatedEvent, KogaKeyboards.Owner(updatedEvent),
                    EventFormatter.OwnerExtra(updatedEvent), ct);
                break;
            case WizardOutcome.NotFound:
                await _bot.SendTextAsync(chatId, "Мероприятие не найдено.", KogaKeyboards.Home, ct);
                break;
            case WizardOutcome.Inactive:
                break;
        }
    }
}

public sealed class DiscoveryHandler(
    FeedService feed,
    FavoritesService favorites,
    MetricsService metrics,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) =>
        data is "find" or "go" or "dis" or "like" or "next" or "undo" or "joinc" or "favs" ||
        data.StartsWith("cat:") || data.StartsWith("join:") || data.StartsWith("fav:") || data.StartsWith("unfav:");

    public async Task HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (cb.Data == "find")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await screen.ReplaceAsync(cb, EventFormatter.CategoriesText,
                KogaKeyboards.CategoryPicker(feed.GetChosenCategories(cb.UserId)), ct);
            return;
        }

        if (cb.Data.StartsWith("cat:") && int.TryParse(cb.Data.AsSpan(4), out var idx))
        {
            var chosen = feed.ToggleCategory(cb.UserId, idx);
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await bot.EditMarkupAsync(cb.ChatId, cb.MessageId, KogaKeyboards.CategoryPicker(chosen), ct);
            return;
        }

        if (cb.Data == "go")
        {
            var res = await feed.StartFeedAsync(cb.UserId, ct);
            if (res.IsFailure)
            {
                await bot.AnswerCallbackAsync(cb.CallbackId, res.Error!.Message, true, ct);
                return;
            }

            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await RenderFeedAsync(cb, res.Value, ct);
            return;
        }

        if (cb.Data is "dis" or "like")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await RenderFeedAsync(cb, await feed.VoteAsync(cb.UserId, cb.Data == "like", ct), ct);
            return;
        }

        if (cb.Data == "next")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await RenderFeedAsync(cb, await feed.NextAsync(cb.UserId, ct), ct);
            return;
        }

        if (cb.Data == "undo")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, "Возвращаем прошлую карточку", ct: ct);
            await RenderFeedAsync(cb, await feed.UndoDislikeAsync(cb.UserId, ct), ct);
            return;
        }

        if (cb.Data == "joinc")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var ev = await feed.GetCurrentForJoinAsync(cb.UserId, ct);
            if (ev is null)
            {
                await RenderFeedAsync(cb, await feed.CurrentAsync(cb.UserId, ct), ct);
                return;
            }

            await metrics.TrackJoinClickAsync(cb.UserId, ev.Id, "feed", ct);
            await RenderJoinAsync(cb, ev, false, ct);
            return;
        }

        if (cb.Data.StartsWith("join:") && long.TryParse(cb.Data.AsSpan(5), out var joinId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var res = await favorites.GetFavoriteAsync(cb.UserId, joinId, ct);
            if (res.IsFailure)
            {
                await RenderFavsAsync(cb, ct);
                return;
            }

            await metrics.TrackJoinClickAsync(cb.UserId, res.Value.Id, "favorites", ct);
            await RenderJoinAsync(cb, res.Value, true, ct);
            return;
        }

        if (cb.Data == "favs")
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            await RenderFavsAsync(cb, ct);
            return;
        }

        if (cb.Data.StartsWith("fav:") && long.TryParse(cb.Data.AsSpan(4), out var favId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
            var res = await favorites.GetFavoriteAsync(cb.UserId, favId, ct);
            if (res.IsFailure)
            {
                await RenderFavsAsync(cb, ct);
                return;
            }

            await screen.ShowEventAsync(cb, res.Value,
                BotKeyboard.Of(
                    [BotButton.Cb("🙌 Пойду", $"join:{res.Value.Id}")],
                    [BotButton.Cb("👎 Не интересно", $"unfav:{res.Value.Id}")],
                    [BotButton.Cb("‹ Назад в избранное", "favs")]),
                ct: ct);
            return;
        }

        if (cb.Data.StartsWith("unfav:") && long.TryParse(cb.Data.AsSpan(6), out var unfavId))
        {
            await bot.AnswerCallbackAsync(cb.CallbackId, "Убрано из избранного", ct: ct);
            await favorites.UnfavoriteAsync(cb.UserId, unfavId, ct);
            await RenderFavsAsync(cb, ct);
        }
    }

    private Task RenderFeedAsync(IncomingCallback cb, FeedState state, CancellationToken ct) =>
        state switch
        {
            FeedState.Expired => screen.ReplaceAsync(
                cb,
                "Сессия поиска устарела. Выбери категории заново.",
                BotKeyboard.Of([BotButton.Cb("Выбрать категории", "find")], KogaKeyboards.ToHome),
                ct),

            FeedState.Empty(var canUndo) => screen.ReplaceAsync(
                cb,
                "🪁 <b>Пока всё просмотрено</b>\nПо выбранным категориям больше нет карточек. Попробуй поменять категории или вернись позже.",
                BotKeyboard.Of(
                    canUndo ? [BotButton.Cb("↩️ Вернуться к прошлому", "undo")] : null,
                    [BotButton.Cb("Изменить категории", "find")],
                    [BotButton.Cb("💜 Избранное", "favs")],
                    KogaKeyboards.ToHome),
                ct),

            FeedState.Card(var ev, var canUndo) => screen.ShowEventAsync(
                cb,
                ev,
                KogaKeyboards.FeedCard(canUndo),
                ct: ct),

            _ => throw new ArgumentOutOfRangeException(nameof(state), state, null)
        };

    private Task RenderJoinAsync(IncomingCallback cb, Event ev, bool fromFav, CancellationToken ct) =>
        screen.ReplaceAsync(cb, EventFormatter.JoinText(ev),
            BotKeyboard.Of(KogaKeyboards.GroupRow(ev),
                [fromFav ? BotButton.Cb("‹ Назад в избранное", "favs") : BotButton.Cb("Продолжить поиск →", "next")],
                KogaKeyboards.ToHome), ct);

    private async Task RenderFavsAsync(IncomingCallback cb, CancellationToken ct)
    {
        var favs = await favorites.GetFavoritesAsync(cb.UserId, ct);
        var text = "💜 <b>Избранное</b>\nОткрой любое понравившееся мероприятие и реши, хочешь ли пойти." +
                   (favs.Count == 0
                       ? "\n\n💌 Здесь пока пусто. Нажимай «Нравится» в ленте, чтобы сохранить мероприятие."
                       : "");
        await screen.ReplaceAsync(cb, text, KogaKeyboards.Favorites(favs), ct);
    }
}

public sealed class BotDispatcher
{
    private readonly IReadOnlyList<ICallbackHandler> _callbacks;
    private readonly WizardHandler _wizard;
    private readonly StatsHandler _stats;
    private readonly MetricsService _metrics;
    private readonly IStateStore _states;
    private readonly IBotPort _bot;
    private readonly ILogger<BotDispatcher> _logger;
    private readonly IUserRepository _users;

    public BotDispatcher(IEnumerable<ICallbackHandler> callbacks, WizardHandler wizard, StatsHandler stats,
        MetricsService metrics, IStateStore states, IBotPort bot, ILogger<BotDispatcher> logger, IUserRepository users)
    {
        _callbacks = callbacks.ToList();
        _wizard = wizard;
        _stats = stats;
        _metrics = metrics;
        _states = states;
        _bot = bot;
        _logger = logger;
        _users = users;
    }

    public async Task DispatchAsync(IncomingUpdate update, CancellationToken ct = default)
    {
        try
        {
            if (update.Callback is { } cb)
            {
                await _users.UpsertAsync(cb.UserId, cb.ChatId, ct);
                if (!_stats.CanHandle(cb.Data))
                    await _metrics.TrackActivityAsync(cb.UserId, ct);

                var handler = _callbacks.FirstOrDefault(h => h.CanHandle(cb.Data));
                if (handler is not null) await handler.HandleAsync(cb, ct);
                else await _bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
                return;
            }

            if (update.Message is { } msg)
            {
                await _users.UpsertAsync(msg.UserId, msg.ChatId, ct);
                if (await _stats.TryHandleCommandAsync(msg, ct))
                    return;

                await _metrics.TrackActivityAsync(msg.UserId, ct);
                if (msg.Text is "/start" or "/menu")
                {
                    _states.ClearAll(msg.UserId);
                    var notifyOn = await _users.IsNotificationsEnabledAsync(msg.UserId, ct);
                    await _bot.SendTextAsync(msg.ChatId, EventFormatter.HomeText, KogaKeyboards.HomeMenu(notifyOn), ct);
                    return;
                }

                await _wizard.TryHandleMessageAsync(msg, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка обработки обновления");
            try
            {
                if (update.Callback is { } cb)
                    await _bot.AnswerCallbackAsync(cb.CallbackId, "Произошла ошибка. Попробуй ещё раз.", true, ct);
                else if (update.Message is { } msg)
                    await _bot.SendTextAsync(msg.ChatId, "⚠️ Произошла ошибка. Нажми /start.", ct: ct);
            }
            catch (Exception notifyEx)
            {
                _logger.LogWarning(notifyEx, "Не удалось уведомить пользователя об ошибке");
            }
        }
    }
}
