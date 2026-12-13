using Domain.helpers;
using Domain.ValueObjects;

namespace Domain.Errors;

public static class EventErrors
{
    public static readonly Error InvalidTitle = new Error("Title",
        $"Название должно быть от {EventTitle.MinLength} до {EventTitle.MaxLength} символов. Попробуй ещё раз",
        ErrorType.Validation);

    public static readonly Error InvalidDescription = new Error("Description",
        $"Описание должно быть от {EventDescription.MinLength} до {EventDescription.MaxLength} символов. Попробуй ещё раз",
        ErrorType.Validation);

    public static readonly Error InvalidPeopleCount =
        new Error("People", $"Количество людей должно быть от {PeopleCount.MinValue} до {PeopleCount.MaxValue}",
            ErrorType.Validation);

    public static readonly Error InvalidDate = new Error("Date",
        "Не формат даты. Формат: ДД.ММ.ГГГГ, например 25.12.2026", ErrorType.Validation);

    public static readonly Error InvalidGroupLink =
        new Error("Group", "Нужна ссылка вида https://t.me/...", ErrorType.Validation);

    public static readonly Error NotFound = new Error("Event.NotFound", "Мероприятие не найдено", ErrorType.NotFound);

    public static readonly Error NotOwner = new Error("Event.NotOwner", "Нет доступа", ErrorType.Unauthorized);

    public static readonly Error InvalidOwnerId =
        new Error("Owner", "Неккоректный номер пользователя", ErrorType.Validation);

    public static readonly Error GroupLinkRequired = new Error("Event.GroupLink.Required",
        "Необходимо указать ссылку на группу", ErrorType.Validation);

    public static readonly Error DateInPast = new Error("Event.Date.Past", "Дата мероприятия не может быть в прошлом",
        ErrorType.Validation);

    public static readonly Error InvalidId = new Error("Event.Id", "Некорректный id мероприятия", ErrorType.Validation);
    public static readonly Error InvalidCategory = new Error("Event.Category", "Некорректная категория", ErrorType.Validation);
}