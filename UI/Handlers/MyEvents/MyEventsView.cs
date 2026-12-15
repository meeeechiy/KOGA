using Application.Services;
using Domain.Entities;
using Infrastructure;

namespace UI.Handlers.MyEvents;

public sealed class MyEventsView(EventService events, IBotPort bot, ScreenHelper screen)
{
    public async Task ShowManageAsync(IncomingCallback cb, CancellationToken ct)
    {
        var list = await events.GetMyEventsAsync(cb.UserId, ct);
        var text = "<b>Мои мероприятия</b>\nЗдесь можно создавать события и управлять уже опубликованными." +
                   (list.Count == 0 ? "\n\n🗓️ У тебя пока нет созданных мероприятий." : string.Empty);
        await screen.ReplaceAsync(cb, text, KogaKeyboards.ManageList(list), ct);
    }

    public async Task<Event?> TryGetOwnedOrManageAsync(IncomingCallback cb, long eventId, CancellationToken ct)
    {
        var res = await events.GetOwnedAsync(cb.UserId, eventId, ct);
        if (!res.IsFailure) return res.Value;

        await bot.AnswerCallbackAsync(cb.CallbackId, "Мероприятие не найдено", ct: ct);
        await ShowManageAsync(cb, ct);
        return null;
    }
}
