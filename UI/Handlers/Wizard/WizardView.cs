using Application.Wizard;
using Infrastructure;

namespace UI.Handlers.Wizard;

public sealed class WizardView(IBotPort bot, ScreenHelper screen)
{
    public async Task<BotState?> HandleOutcomeAsync(long chatId, WizardOutcome outcome, CancellationToken ct)
    {
        switch (outcome)
        {
            case WizardOutcome.ValidationFailed(var error):
                await bot.SendTextAsync(chatId, error.Message, ct: ct);
                return BotState.Wizard;

            case WizardOutcome.NextStep(var nextStep):
                await bot.SendTextAsync(chatId, WizardStepPresenter.PromptHtml(nextStep.Key),
                    KogaKeyboards.WizardStep(nextStep, false), ct);
                return BotState.Wizard;

            case WizardOutcome.Created:
                await bot.SendTextAsync(chatId,
                    "✅ <b>Мероприятие создано!</b>\nАнкета появится в поиске по выбранной категории.",
                    BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")],
                        [BotButton.Cb("🔎 Посмотреть в поиске", "find")], KogaKeyboards.ToHome), ct);
                return BotState.ManageEvents;

            case WizardOutcome.Updated(var updatedEvent):
                await bot.SendTextAsync(chatId, "✅ Изменения сохранены!", ct: ct);
                await screen.SendEventAsync(chatId, updatedEvent, KogaKeyboards.Owner(updatedEvent),
                    EventFormatter.OwnerExtra(updatedEvent), ct);
                return BotState.ManageEvents;

            case WizardOutcome.NotFound:
                await bot.SendTextAsync(chatId, "Мероприятие не найдено.", KogaKeyboards.Home, ct);
                return BotState.MainMenu;

            case WizardOutcome.Inactive:
            default:
                return null;
        }
    }
}
