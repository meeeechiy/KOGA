using FakeItEasy;
using Infrastructure;
using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class ScreenHelperTests
{
    [Test]
    public async Task ReplaceAsync_WhenMessageHasNoPhoto_EditsText()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("menu", messageHasPhoto: false);
        var kb = KogaKeyboards.Home;

        await screen.ReplaceAsync(cb, "<b>Hi</b>", kb);

        A.CallTo(() => bot.EditTextAsync(cb.ChatId, cb.MessageId, "<b>Hi</b>", kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SafeDeleteAsync(A<long>._, A<int>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task ReplaceAsync_WhenMessageHasPhoto_DeletesAndSendsText()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("menu", messageHasPhoto: true);
        var kb = KogaKeyboards.Home;

        await screen.ReplaceAsync(cb, "<b>Hi</b>", kb);

        A.CallTo(() => bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SendTextAsync(cb.ChatId, "<b>Hi</b>", kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task SendEventAsync_WithPhoto_SendsPhoto()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var ev = UiTestData.RestoreEvent(photoFileId: "file_123");
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.SendEventAsync(100, ev, kb);

        A.CallTo(() => bot.SendPhotoAsync(100, "file_123", expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task SendEventAsync_WithoutPhoto_SendsText()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var ev = UiTestData.RestoreEvent(photoFileId: null);
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.SendEventAsync(100, ev, kb);

        A.CallTo(() => bot.SendTextAsync(100, expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task ShowEventAsync_TextToText_EditsText()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("my:1", messageHasPhoto: false);
        var ev = UiTestData.RestoreEvent(photoFileId: null);
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.ShowEventAsync(cb, ev, kb);

        A.CallTo(() => bot.EditTextAsync(cb.ChatId, cb.MessageId, expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SafeDeleteAsync(A<long>._, A<int>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task ShowEventAsync_PhotoToPhoto_EditsPhoto()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("my:1", messageHasPhoto: true);
        var ev = UiTestData.RestoreEvent(photoFileId: "file_123");
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.ShowEventAsync(cb, ev, kb);

        A.CallTo(() => bot.EditPhotoAsync(cb.ChatId, cb.MessageId, "file_123", expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SafeDeleteAsync(A<long>._, A<int>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task ShowEventAsync_PhotoToText_DeletesAndSendsText()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("my:1", messageHasPhoto: true);
        var ev = UiTestData.RestoreEvent(photoFileId: null);
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.ShowEventAsync(cb, ev, kb);

        A.CallTo(() => bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SendTextAsync(cb.ChatId, expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task ShowEventAsync_TextToPhoto_DeletesAndSendsPhoto()
    {
        var bot = A.Fake<IBotPort>();
        var screen = new ScreenHelper(bot);
        var cb = UiTestData.Callback("my:1", messageHasPhoto: false);
        var ev = UiTestData.RestoreEvent(photoFileId: "file_123");
        var kb = KogaKeyboards.Owner(ev);
        var expectedText = EventFormatter.CardText(ev);

        await screen.ShowEventAsync(cb, ev, kb);

        A.CallTo(() => bot.SafeDeleteAsync(cb.ChatId, cb.MessageId, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SendPhotoAsync(cb.ChatId, "file_123", expectedText, kb, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
