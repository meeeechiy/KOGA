using Application.Services;
using Domain.Entities;
using Infrastructure;

namespace UI.Handlers.Discovery;

public sealed class DiscoveryView(FavoritesService favorites, ScreenHelper screen)
{
    public Task RenderFeedAsync(IncomingCallback cb, FeedState state, CancellationToken ct) =>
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

    public Task RenderJoinAsync(IncomingCallback cb, Event ev, bool fromFav, CancellationToken ct) =>
        screen.ReplaceAsync(cb, EventFormatter.JoinText(ev),
            BotKeyboard.Of(KogaKeyboards.GroupRow(ev),
                [fromFav ? BotButton.Cb("‹ Назад в избранное", "favs") : BotButton.Cb("Продолжить поиск →", "next")],
                KogaKeyboards.ToHome), ct);

    public async Task RenderFavsAsync(IncomingCallback cb, CancellationToken ct)
    {
        var favs = await favorites.GetFavoritesAsync(cb.UserId, ct);
        var text = "💜 <b>Избранное</b>\nОткрой любое понравившееся мероприятие и реши, хочешь ли пойти." +
                   (favs.Count == 0
                       ? "\n\n💌 Здесь пока пусто. Нажимай «Нравится» в ленте, чтобы сохранить мероприятие."
                       : "");
        await screen.ReplaceAsync(cb, text, KogaKeyboards.Favorites(favs), ct);
    }
}
