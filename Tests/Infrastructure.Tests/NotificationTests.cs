using System.Reflection;
using System.Runtime.CompilerServices;
using Application.Repositories;
using Domain.Entities;
using Domain.ValueObjects;
using FakeItEasy;
using Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NUnit.Framework;

namespace Infrastructure.Tests;

[TestFixture]
public class DailyNotificationServiceTests
{
    private static DailyNotificationSender CreateService(
        IUserRepository users,
        IEventRepository events,
        IBotPort bot,
        NotificationOptions? options = null)
    {
        var opts = Options.Create(options ?? new NotificationOptions());

        return new DailyNotificationSender(
            users,
            events,
            bot,
            opts,
            NullLogger<DailyNotificationSender>.Instance);
    }

    private static BotUser CreateUser(long userId = 1, long chatId = 100, bool notifyEnabled = true) =>
        BotUser.Create(userId, chatId, notifyEnabled).Value;

    private static Event CreateDummyEvent()
    {
        var ev = (Event)RuntimeHelpers.GetUninitializedObject(typeof(Event));
        var category = (Category)RuntimeHelpers.GetUninitializedObject(typeof(Category));
        var title = (EventTitle)RuntimeHelpers.GetUninitializedObject(typeof(EventTitle));

        SetPropertyOrField(category, "Emoji", "🎉");
        SetPropertyOrField(category, "Name", "Тест");
        SetPropertyOrField(title, "Value", "Событие");

        SetPropertyOrField(ev, "Category", category);
        SetPropertyOrField(ev, "Title", title);

        return ev;
    }

    private static void SetPropertyOrField(object target, string name, object? value)
    {
        var type = target.GetType();
        var prop = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop is not null && prop.CanWrite)
        {
            prop.SetValue(target, value);
            return;
        }

        var backingField = type.GetField($"<{name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
                           ?? type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        backingField?.SetValue(target, value);
    }

    [Test]
    public async Task SendBatchAsync_WhenUnseenEventsExist_SendsMessageAndMarksNotified()
    {
        var user = CreateUser(userId: 1, chatId: 100, notifyEnabled: true);
        var ev = CreateDummyEvent();
        var today = new DateOnly(2026, 12, 12);

        var users = A.Fake<IUserRepository>();
        var events = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();

        A.CallTo(() => users.GetDueForNotificationAsync(A<DateOnly>._, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<BotUser>>([user]));

        A.CallTo(() => events.GetUnseenAsync(1, 3, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<Event>>([ev]));

        var service = CreateService(users, events, bot);

        await service.SendBatchAsync(today);

        A.CallTo(() => bot.SendTextAsync(
                100,
                A<string>._,
                A<BotKeyboard?>._,
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        A.CallTo(() => users.MarkNotifiedAsync(1, today, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task SendBatchAsync_WhenNoUnseenEvents_DoesNotSendMessage()
    {
        var user = CreateUser(userId: 1, chatId: 100, notifyEnabled: true);
        var today = new DateOnly(2026, 12, 12);

        var users = A.Fake<IUserRepository>();
        var events = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();

        A.CallTo(() => users.GetDueForNotificationAsync(A<DateOnly>._, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<BotUser>>([user]));

        A.CallTo(() => events.GetUnseenAsync(1, 3, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<Event>>([]));

        var service = CreateService(users, events, bot);

        await service.SendBatchAsync(today);

        A.CallTo(() => bot.SendTextAsync(
                A<long>._,
                A<string>._,
                A<BotKeyboard?>._,
                A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task SendBatchAsync_WhenBotBlocked_DisablesNotifications()
    {
        var user = CreateUser(userId: 1, chatId: 100, notifyEnabled: true);
        var ev = CreateDummyEvent();
        var today = new DateOnly(2026, 12, 12);

        var users = A.Fake<IUserRepository>();
        var events = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();

        A.CallTo(() => users.GetDueForNotificationAsync(A<DateOnly>._, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<BotUser>>([user]));

        A.CallTo(() => events.GetUnseenAsync(1, 3, A<CancellationToken>._))
            .Returns(Task.FromResult<IReadOnlyList<Event>>([ev]));

        A.CallTo(() => bot.SendTextAsync(
                A<long>._,
                A<string>._,
                A<BotKeyboard?>._,
                A<CancellationToken>._))
            .ThrowsAsync(new BotBlockedByUserException("blocked", new Exception()));

        var service = CreateService(users, events, bot);

        await service.SendBatchAsync(today);

        A.CallTo(() => users.SetNotificationsAsync(1, false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        A.CallTo(() => users.MarkNotifiedAsync(A<long>._, A<DateOnly>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public void TryParseFromStrings_WhenEmptyOrNull_UsesDefaults()
    {
        var ok = NotificationOptions.TryParseFromStrings(null, "  ", "", out var options, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(error, Is.Null);
            Assert.That(options.SendHour, Is.EqualTo(17));
            Assert.That(options.SendMinute, Is.EqualTo(0));
            Assert.That(options.UtcOffsetHours, Is.EqualTo(3));
        });
    }

    [Test]
    public void TryParseFromStrings_WithValidValues_ParsesAndTrims()
    {
        var ok = NotificationOptions.TryParseFromStrings(" 9 ", "30", "-5", out var options, out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.True);
            Assert.That(error, Is.Null);
            Assert.That(options.SendHour, Is.EqualTo(9));
            Assert.That(options.SendMinute, Is.EqualTo(30));
            Assert.That(options.UtcOffsetHours, Is.EqualTo(-5));
        });
    }

    [TestCase("24", null, null)]
    [TestCase("-1", null, null)]
    [TestCase("abc", null, null)]
    [TestCase(null, "60", null)]
    [TestCase(null, null, "15")]
    [TestCase(null, null, "-13")]
    public void TryParseFromStrings_WithInvalidValues_ReturnsFalseWithError(
        string? sendHourRaw,
        string? sendMinuteRaw,
        string? utcOffsetHoursRaw)
    {
        var ok = NotificationOptions.TryParseFromStrings(
            sendHourRaw,
            sendMinuteRaw,
            utcOffsetHoursRaw,
            out _,
            out var error);

        Assert.Multiple(() =>
        {
            Assert.That(ok, Is.False);
            Assert.That(error, Is.Not.Null.And.Not.Empty);
        });
    }
}