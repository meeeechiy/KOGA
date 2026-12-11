using Domain.helpers;

namespace Domain.Errors;

public static class UserErrors
{
    public static readonly Error InvalidUserId = new("User.Id", "Некорректный идентификатор пользователя.", ErrorType.Validation);

    public static readonly Error InvalidChatId = new("User.ChatId", "Некорректный идентификатор чата.", ErrorType.Validation);
}