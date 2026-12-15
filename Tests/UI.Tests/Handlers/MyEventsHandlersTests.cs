using Application.Repositories;
using Application.Services;
using Domain.Entities;
using FakeItEasy;
using Infrastructure;
using UI.Handlers.MyEvents;
using UI.Tests.TestHelpers;

namespace UI.Tests.Handlers;

[TestFixture]
public sealed class MyEventsHandlersTests
{
    private static MyEventsView CreateView(IEventRepository repo, IBotPort bot) =>
        new(new EventService(repo), bot, new ScreenHelper(bot));

    [Test]
    public async Task ManageListHandler_WhenEmpty_ShowsEmptyPlaceholderAndReturnsManageEvents()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        A.CallTo(() => repo.GetByOwnerAsync(10, A<CancellationToken>._)).Returns([]);
        var handler = new ManageListHandler(CreateView(repo, bot), bot);

        var next = await handler.HandleAsync(UiTestData.Callback("manage", userId: 10));

        Assert.That(next, Is.EqualTo(BotState.ManageEvents));
        A.CallTo(() => bot.EditTextAsync(100, 50, A<string>.That.Contains("пока нет созданных"),
                A<BotKeyboard>.That.Matches(kb => UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "new")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task OpenMyEventHandler_WithInvalidId_ReturnsNull()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        var handler = new OpenMyEventHandler(CreateView(repo, bot), bot, new ScreenHelper(bot));

        var next = await handler.HandleAsync(UiTestData.Callback("my:bad"));

        Assert.That(next, Is.Null);
    }

    [Test]
    public async Task OpenMyEventHandler_WhenNotOwnedOrMissing_AnswersNotFoundAndShowsManageList()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        A.CallTo(() => repo.GetByIdAsync(7, A<CancellationToken>._)).Returns((Event?)null);
        A.CallTo(() => repo.GetByOwnerAsync(10, A<CancellationToken>._)).Returns([]);
        var handler = new OpenMyEventHandler(CreateView(repo, bot), bot, new ScreenHelper(bot));

        var next = await handler.HandleAsync(UiTestData.Callback("my:7", userId: 10));

        Assert.That(next, Is.EqualTo(BotState.ManageEvents));
        A.CallTo(() => bot.AnswerCallbackAsync("cb-1", "Мероприятие не найдено", false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.EditTextAsync(100, 50, A<string>.That.Contains("Мои мероприятия"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task OpenMyEventHandler_WhenOwned_ShowsOwnerCard()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        var ev = UiTestData.RestoreEvent(id: 7, ownerId: 10, photoFileId: null);
        var expectedText = EventFormatter.CardText(ev);
        A.CallTo(() => repo.GetByIdAsync(7, A<CancellationToken>._)).Returns(ev);
        var handler = new OpenMyEventHandler(CreateView(repo, bot), bot, new ScreenHelper(bot));

        var next = await handler.HandleAsync(UiTestData.Callback("my:7", userId: 10));

        Assert.That(next, Is.EqualTo(BotState.ManageEvents));
        A.CallTo(() => bot.EditTextAsync(100, 50, expectedText,
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "edit:7") &&
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "del:7")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task ConfirmDeleteHandler_WithValidOwnedEvent_RendersConfirmationPrompt()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        var ev = UiTestData.RestoreEvent(id: 7, ownerId: 10, title: "Кино");
        A.CallTo(() => repo.GetByIdAsync(7, A<CancellationToken>._)).Returns(ev);
        var handler = new ConfirmDeleteHandler(CreateView(repo, bot), bot, new ScreenHelper(bot));

        var invalid = await handler.HandleAsync(UiTestData.Callback("del:abc", userId: 10));
        var valid = await handler.HandleAsync(UiTestData.Callback("del:7", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid, Is.Null);
            Assert.That(valid, Is.EqualTo(BotState.ManageEvents));
        }

        A.CallTo(() => bot.EditTextAsync(100, 50, A<string>.That.Contains("Удалить мероприятие «Кино»?"),
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "delok:7") &&
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "my:7")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task DeleteEventHandler_DeletesOwnedEventAndRefreshesManageList()
    {
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        var ev = UiTestData.RestoreEvent(id: 7, ownerId: 10);
        A.CallTo(() => repo.GetByIdAsync(7, A<CancellationToken>._)).Returns(ev);
        A.CallTo(() => repo.GetByOwnerAsync(10, A<CancellationToken>._)).Returns([]);
        var handler = new DeleteEventHandler(new EventService(repo), CreateView(repo, bot), bot);

        var invalid = await handler.HandleAsync(UiTestData.Callback("delok:bad", userId: 10));
        var valid = await handler.HandleAsync(UiTestData.Callback("delok:7", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid, Is.Null);
            Assert.That(valid, Is.EqualTo(BotState.ManageEvents));
        }

        A.CallTo(() => repo.DeleteAsync(7, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.AnswerCallbackAsync("cb-1", "Удалено", false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
