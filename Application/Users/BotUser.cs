using Domain.Errors;
using Domain.helpers;

namespace Application.Users;

public class BotUser
{
    public long UserId { get; private set; }
    public long ChatId { get; private set; }
    public bool NotifyEnabled { get; private set; }
    public DateOnly? LastNotifiedDate { get; private set; }

    private BotUser(long userId, long chatId, bool notifyEnabled)
    {
        UserId = userId;
        ChatId = chatId;
        NotifyEnabled = notifyEnabled;
    }
    private BotUser()
    {
    }
    public void MarkNotified(DateOnly date)
    {
        LastNotifiedDate = date;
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

    public void ChangeChatId(long chatId)
    {
        if (chatId == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(chatId));
        }

        ChatId = chatId;
    }
}