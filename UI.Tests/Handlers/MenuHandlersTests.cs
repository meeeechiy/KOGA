using Application.Repositories;
using FakeItEasy;
using Infrastructure;
using UI.Handlers.Menu;
using UI.Tests.TestHelpers;

namespace UI.Tests.Handlers;

[TestFixture]
public sealed class MenuHandlersTests
{
    [Test]
    public async Task OpenMenuHandler_AnswersReplacesScreenAndReturnsMainMenu()
    {
        var users = A.Fake<IUserRepository>();
        var bot = A.Fake<IBotPort>();
        A.CallTo(() => users.IsNotificationsEnabledAsync(10, A<CancellationToken>._)).Returns(true);
        var handler = new OpenMenuHandler(users, bot, new ScreenHelper(bot));
        var cb = UiTestData.Callback("menu", userId: 10);

        Assert.That(handler.CanHandle("menu"), Is.True);
        Assert.That(handler.CanHandle("menu:notify"), Is.False);

        var next = await handler.HandleAsync(cb);

        Assert.That(next, Is.EqualTo(BotState.MainMenu));
        A.CallTo(() => bot.AnswerCallbackAsync(cb.CallbackId, null, false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.EditTextAsync(cb.ChatId, cb.MessageId, EventFormatter.HomeText,
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "menu:notify" && b.Text.Contains("вкл"))),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task ToggleNotifyHandler_MenuNotify_FlipsNotificationSetting()
    {
        var users = A.Fake<IUserRepository>();
        var bot = A.Fake<IBotPort>();
        A.CallTo(() => users.IsNotificationsEnabledAsync(10, A<CancellationToken>._)).Returns(true);
        var handler = new ToggleNotifyHandler(users, bot);
        var cb = UiTestData.Callback("menu:notify", userId: 10);

        var next = await handler.HandleAsync(cb);

        Assert.That(next, Is.Null);
        A.CallTo(() => users.SetNotificationsAsync(10, false, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.AnswerCallbackAsync(cb.CallbackId, "Уведомления отключены", false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.EditMarkupAsync(cb.ChatId, cb.MessageId,
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "menu:notify" && b.Text.Contains("выкл"))),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [TestCase("notify:on", true, "notify:off")]
    [TestCase("notify:off", false, "notify:on")]
    public async Task ToggleNotifyHandler_DirectNotify_UpdatesSettingAndKeyboard(
        string data,
        bool expectedEnabled,
        string expectedOppositeButton)
    {
        var users = A.Fake<IUserRepository>();
        var bot = A.Fake<IBotPort>();
        var handler = new ToggleNotifyHandler(users, bot);
        var cb = UiTestData.Callback(data, userId: 10);

        var next = await handler.HandleAsync(cb);

        Assert.That(next, Is.Null);
        A.CallTo(() => users.SetNotificationsAsync(10, expectedEnabled, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.EditMarkupAsync(cb.ChatId, cb.MessageId,
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == expectedOppositeButton)),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
