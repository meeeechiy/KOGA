using Application.Services;
using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class OpenEditMenuHandler(
    WizardEngine wizard,
    EventService events,
    IBotPort bot,
    ScreenHelper screen) : ICallbackHandler
{
    public bool CanHandle(string data) => data.StartsWith("edit:");

    public async Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default)
    {
        if (!cb.TryParseId("edit:", out var editId)) return null;

        await bot.AnswerCallbackAsync(cb.CallbackId, ct: ct);
        var owned = await events.GetOwnedAsync(cb.UserId, editId, ct);
        if (owned.IsFailure) return BotState.ManageEvents;

        var rows = wizard.OrderedSteps
            .Select(s => (IReadOnlyList<BotButton>)
            [
                BotButton.Cb(WizardStepPresenter.DisplayName(s.Key),
                    $"ef:{editId}:{s.Key.ToString().ToLowerInvariant()}")
            ])
            .Append([BotButton.Cb("‹ Назад", $"my:{editId}")])
            .ToList();

        await screen.ReplaceAsync(cb, "Что изменить?", new BotKeyboard(rows), ct);
        return BotState.ManageEvents;
    }
}
