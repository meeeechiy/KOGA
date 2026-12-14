using Domain.Entities;
using Domain.Errors;
using NUnit.Framework;

namespace DomainTests.EntitiesTests;

[TestFixture]
public class BotUserTests
{
    [TestCase(1, 1, true)]
    [TestCase(123, 456, false)]
    [TestCase(123, -456, true)]
    public void Create_ValidUser_ReturnsSuccess(long userId, long chatId, bool notifyEnabled)
    {
        var result = BotUser.Create(userId, chatId, notifyEnabled);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.UserId, Is.EqualTo(userId));
        Assert.That(result.Value.ChatId, Is.EqualTo(chatId));
        Assert.That(result.Value.NotifyEnabled, Is.EqualTo(notifyEnabled));
        Assert.That(result.Value.LastNotifiedDate, Is.Null);
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(long.MinValue)]
    public void Create_InvalidUserId_ReturnsFailure(long userId)
    {
        var result = BotUser.Create(userId, 1, true);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.InvalidUserId));
    }

    [Test]
    public void Create_ZeroChatId_ReturnsFailure()
    {
        var result = BotUser.Create(123, 0, true);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.InvalidChatId));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EnableNotifications_EnablesNotifications(bool initialState)
    {
        var user = BotUser.Create(1, 1, initialState).Value;
        user.EnableNotifications();
        Assert.That(user.NotifyEnabled, Is.True);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void DisableNotifications_DisablesNotifications(bool initialState)
    {
        var user = BotUser.Create(1, 1, initialState).Value;
        user.DisableNotifications();
        Assert.That(user.NotifyEnabled, Is.False);
    }

    [TestCase(789)]
    [TestCase(-789)]
    public void ChangeChatId_ValidChatId_UpdatesChatId(long newChatId)
    {
        var user = BotUser.Create(1, 1, true).Value;
        var result = user.ChangeChatId(newChatId);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(user.ChatId, Is.EqualTo(newChatId));
        Assert.That(user.UserId, Is.EqualTo(1));
        Assert.That(user.NotifyEnabled, Is.True);
    }

    [Test]
    public void ChangeChatId_InvalidChatId_KeepsPreviousChatId()
    {
        var user = BotUser.Create(1, 1, true).Value;
        var result = user.ChangeChatId(0);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(UserErrors.InvalidChatId));
        Assert.That(user.ChatId, Is.EqualTo(1));
    }

    [Test]
    public void MarkNotified_SavesNotificationDate()
    {
        var user = BotUser.Create(1, 1, true).Value;
        var date = new DateOnly(2026, 12, 14);
        user.MarkNotified(date);
        Assert.That(user.LastNotifiedDate, Is.EqualTo(date));
    }
}