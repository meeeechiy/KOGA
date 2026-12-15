using Application.Repositories;
using Infrastructure;

namespace UI.Handlers.Menu;

public sealed class OpenMenuHandler(
    IUserRepository users,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data == "menu";

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var notifyOn = await users.IsNotificationsEnabledAsync(cb.UserId, ct);
        await screen.ReplaceAsync(cb, EventFormatter.HomeText, KogaKeyboards.HomeMenu(notifyOn), ct);
        return BotState.MainMenu;
    }
}
