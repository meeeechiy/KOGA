using Koga.Bot.Application;

namespace Koga.Bot.Presentation.Handlers.Wizard;

public class WizardView(IBotPort bot, ScreenHelper screen)
{
    public async Task<BotState?> HandleOutcomeAsync(long chatId, WizardOutcome outcome, CancellationToken ct)
    {
        switch (outcome.Status)
        {
            case WizardStatus.ValidationFailed:
                await bot.SendTextAsync(chatId, outcome.Error ?? "Некорректный ввод.", ct: ct);
                return BotState.Wizard;

            case WizardStatus.NextStep when outcome.NextStep is not null:
                await bot.SendTextAsync(chatId, outcome.NextStep.PromptHtml,
                    KogaKeyboards.WizardStep(outcome.NextStep, false), ct);
                return BotState.Wizard;

            case WizardStatus.Created:
                await bot.SendTextAsync(chatId,
                    "✅ <b>Мероприятие создано!</b>\nАнкета появится в поиске по выбранной категории.",
                    BotKeyboard.Of([BotButton.Cb("🗂️ Мои мероприятия", "manage")],
                        [BotButton.Cb("🔎 Посмотреть в поиске", "find")], KogaKeyboards.ToHome), ct);
                return BotState.ManageEvents;

            case WizardStatus.Updated when outcome.UpdatedEvent is not null:
                await bot.SendTextAsync(chatId, "✅ Изменения сохранены!", ct: ct);
                await screen.SendEventAsync(chatId, outcome.UpdatedEvent, KogaKeyboards.Owner(outcome.UpdatedEvent),
                    EventFormatter.OwnerExtra(outcome.UpdatedEvent), ct);
                return BotState.ManageEvents;

            case WizardStatus.NotFound:
                await bot.SendTextAsync(chatId, "Мероприятие не найдено.", KogaKeyboards.Home, ct);
                return BotState.MainMenu;

            default:
                return null;
        }
    }
}