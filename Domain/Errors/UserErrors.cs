using Domain.helpers;

namespace Domain.Errors;

public static class UserErrors
{
    public static readonly Error InvalidUserId = new("Id", "Некорректный идентификатор пользователя.", ErrorType.Validation);

    public static readonly Error InvalidChatId = new("ChatId", "Некорректный идентификатор чата.", ErrorType.Validation);
}