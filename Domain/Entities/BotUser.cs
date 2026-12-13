using Domain.Errors;
using Domain.helpers;

namespace Domain.Entities;

public class BotUser
{
    public long UserId { get; private set; }
    public long ChatId { get; private set; }
    public bool NotifyEnabled { get; private set; }
    public DateOnly? LastNotifiedDate { get; private set; }

    private BotUser()
    {
    }

    private BotUser(long userId, long chatId, bool notifyEnabled)
    {
        UserId = userId;
        ChatId = chatId;
        NotifyEnabled = notifyEnabled;
    }

    public static Result<BotUser> Create(long userId, long chatId, bool notifyEnabled)
    {
        if (userId <= 0)
        {
            return Result<BotUser>.Fail(UserErrors.InvalidUserId);
        }

        if (chatId == 0)
        {
            return Result<BotUser>.Fail(UserErrors.InvalidChatId);
        }

        return Result<BotUser>.Ok(new BotUser(userId, chatId, notifyEnabled));
    }

    public void EnableNotifications()
    {
        NotifyEnabled = true;
    }

    public void DisableNotifications()
    {
        NotifyEnabled = false;
    }

    public Result ChangeChatId(long chatId)
    {
        if (chatId == 0)
        {
            return Result.Fail(UserErrors.InvalidChatId);
        }

        ChatId = chatId;
        return Result.Ok();
    }

    public void MarkNotified(DateOnly date)
    {
        LastNotifiedDate = date;
    }
}
