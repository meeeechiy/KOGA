using System.Net;
using Application;
using Application.Wizard;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure;

namespace UI;

public static class EventFormatter
{
    public const string HomeText =
        "Привет! 👋\n\n<b>Найди своих людей</b>\n" +
        "Создавай встречи, листай мероприятия и сохраняй понравившиеся в избранное.";

    public const string CategoriesText =
        "<b>Что ищем сегодня?</b>\nВыбери одну или несколько категорий — " +
        "в ленте покажутся мероприятия сразу из всех выбранных.\n\n" +
        "«Нравится» — в избранное, «Не интересно» — пропустить, «Пойду» — ссылка на группу.";

    public static string Esc(string? s) => WebUtility.HtmlEncode(s ?? string.Empty);

    public static string CardText(Event e, string extra = "")
    {
        var head = string.IsNullOrEmpty(e.PhotoFileId)
            ? $"{Esc(e.Category.Emoji)} "
            : string.Empty;

        return
            $"{head}<b>{Esc(e.Title.Value)}</b>\n" +
            $"🏷 {Esc(e.Category.Name)}\n\n" +
            $"{Esc(e.Description.Value)}\n\n" +
            $"📅 {Esc(e.Date?.ToString() ?? "Дата не указана")}\n" +
            $"👥 Количество участников: {e.PeopleCount.Value}{extra}";
    }

    public static string OwnerExtra(Event e) =>
        HasValidGroup(e) ? string.Empty : "\n\n🔗 Ссылка на Telegram-группу не добавлена.";

    public static string JoinText(Event e)
    {
        var text =
            $"🎉 <b>Отличный выбор!</b>\nТы собираешься на «{Esc(e.Title.Value)}». Свяжись с организатором и уточни детали встречи.";
        if (!HasValidGroup(e)) text += "\n\n🔗 Организатор пока не добавил ссылку на Telegram-группу.";
        return text;
    }

    public static bool HasValidGroup(Event e) => e.GroupLink is not null;
}

public static class KogaKeyboards
{
    public static readonly IReadOnlyList<BotButton> ToHome = [BotButton.Cb("🏠 На главную", "menu")];

    public static BotKeyboard Home => HomeMenu(true);

    public static BotKeyboard HomeMenu(bool notifyEnabled) => BotKeyboard.Of(
        [BotButton.Cb("🗂️ Мои мероприятия", "manage")],
        [BotButton.Cb("🔎 Найти мероприятие", "find")],
        [BotButton.Cb("💜 Избранное", "favs")],
        [
            notifyEnabled
                ? BotButton.Cb("🔔 Уведомления: вкл", "menu:notify")
                : BotButton.Cb("🔕 Уведомления: выкл", "menu:notify")
        ]);

    public static IReadOnlyList<BotButton> GroupRow(Event e) =>
        EventFormatter.HasValidGroup(e)
            ? [BotButton.Link("↗ Открыть группу мероприятия", e.GroupLink.Value)]
            : [];

    public static BotKeyboard Owner(Event e) => BotKeyboard.Of(
        GroupRow(e),
        [BotButton.Cb("✏️ Редактировать", $"edit:{e.Id}"), BotButton.Cb("🗑 Удалить", $"del:{e.Id}")],
        [BotButton.Cb("‹ К моим мероприятиям", "manage")]
    );

    public static BotKeyboard ManageList(IReadOnlyList<Event> events)
    {
        var rows = new List<IReadOnlyList<BotButton>> { new[] { BotButton.Cb("+ Создать мероприятие", "new") } };
        rows.AddRange(events.Select(e => (IReadOnlyList<BotButton>)
        [
            BotButton.Cb($"{e.Category.Emoji} {e.Title.Value} · {e.Date?.ToString() ?? "Дата не указана"}",
                $"my:{e.Id}")
        ]));
        rows.Add(ToHome);
        return new BotKeyboard(rows);
    }

    public static BotKeyboard WizardStep(IWizardStep step, bool editing)
    {
        var rows = new List<IReadOnlyList<BotButton>>();
        if (step.InputKind == WizardInputKind.Choice)
        {
            var choices = WizardStepPresenter.ChoiceButtons(step.Key);
            for (var i = 0; i < choices.Count; i += 2) rows.Add(choices.Skip(i).Take(2).ToList());
        }

        if (step.IsSkippable) rows.Add([BotButton.Cb(editing ? "🗑 Очистить" : "Пропустить →", "skip")]);
        rows.Add([BotButton.Cb("❌ Отмена", "cancel")]);
        return new BotKeyboard(rows);
    }

    public static BotKeyboard CategoryPicker(IReadOnlySet<Category> chosen)
    {
        var cats = Category.All.Select((c, i) =>
            BotButton.Cb((chosen.Contains(c) ? "✅ " : "") + $"{c.Emoji} {c.Name}", $"cat:{i}")).ToList();
        var rows = new List<IReadOnlyList<BotButton>>();
        for (var i = 0; i < cats.Count; i += 2) rows.Add(cats.Skip(i).Take(2).ToList());
        rows.Add([BotButton.Cb("Показать мероприятия →", "go")]);
        rows.Add(ToHome);
        return new BotKeyboard(rows);
    }

    public static BotKeyboard FeedCard(bool canUndo) => BotKeyboard.Of(
        [BotButton.Cb("🙌 Пойду", "joinc"), BotButton.Cb("💜 Нравится", "like")],
        [BotButton.Cb("👎 Не интересно", "dis")],
        canUndo ? [BotButton.Cb("↩️ Вернуться к прошлому", "undo")] : null,
        [BotButton.Cb("‹ К категориям", "find")]);

    public static BotKeyboard Favorites(IReadOnlyList<Event> favs)
    {
        var rows = favs.Select(e => (IReadOnlyList<BotButton>)
        [
            BotButton.Cb($"{e.Category.Emoji} {e.Title.Value} · {e.Date?.ToString() ?? "Дата не указана"}",
                $"fav:{e.Id}")
        ]).ToList();
        rows.Add([BotButton.Cb("🔎 Искать мероприятия", "find")]);
        rows.Add(ToHome);
        return new BotKeyboard(rows);
    }
}

public static class WizardStepPresenter
{
    public static string DisplayName(WizardStepKey key) => key switch
    {
        WizardStepKey.Title => "Название",
        WizardStepKey.Category => "Категория",
        WizardStepKey.Date => "Дата",
        WizardStepKey.Photo => "Фото",
        WizardStepKey.Description => "Описание",
        WizardStepKey.People => "Участники",
        WizardStepKey.Group => "Ссылка на группу",
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };

    public static string PromptHtml(WizardStepKey key) => key switch
    {
        WizardStepKey.Title => $"📝 Введи <b>название</b> мероприятия (до {EventTitle.MaxLength} символов).",
        WizardStepKey.Category => "🏷 Выбери <b>категорию</b> мероприятия.",
        WizardStepKey.Date => "📅 Введи <b>дату</b> в формате ДД.ММ.ГГГГ, например 25.12.2026.",
        WizardStepKey.Photo => "📷 Отправь <b>фото</b> мероприятия.",
        WizardStepKey.Description =>
            $"💬 Напиши <b>описание</b>: что будете делать, кого ждёте (до {EventDescription.MaxLength} символов).",
        WizardStepKey.People =>
            $"👥 Сколько будет <b>человек</b>? Введи число от {PeopleCount.MinValue} до {PeopleCount.MaxValue}.",
        WizardStepKey.Group => "🔗 Пришли <b>ссылку на Telegram-группу</b> (https://t.me/...).",
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null)
    };

    public static IReadOnlyList<BotButton> ChoiceButtons(WizardStepKey key) => key switch
    {
        WizardStepKey.Category => Category.All
            .Select((c, i) => BotButton.Cb($"{c.Emoji} {c.Name}", $"ccat:{i}"))
            .ToList(),
        _ => []
    };
}