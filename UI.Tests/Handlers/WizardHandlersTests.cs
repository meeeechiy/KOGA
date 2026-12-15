using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Application.Wizard;
using Domain.Entities;
using FakeItEasy;
using Infrastructure;
using UI.Handlers.Wizard;
using UI.Tests.TestHelpers;

namespace UI.Tests.Handlers;

[TestFixture]
public sealed class WizardHandlersTests
{
    private static (FakeStateStore States, IEventRepository Repo, IBotPort Bot, WizardEngine Wizard, WizardView View) CreateEnv()
    {
        var states = new FakeStateStore();
        var repo = A.Fake<IEventRepository>();
        var bot = A.Fake<IBotPort>();
        var tracker = A.Fake<IMetricsTracker>();
        var wizard = UiTestData.CreateWizardEngine(states, repo, tracker);
        var view = new WizardView(bot, new ScreenHelper(bot));
        return (states, repo, bot, wizard, view);
    }

    [Test]
    public async Task StartCreateHandler_StartsWizardDeletesOldMessageAndPromptsTitle()
    {
        var (_, _, bot, wizard, _) = CreateEnv();
        var handler = new StartCreateHandler(wizard, bot);

        var next = await handler.HandleAsync(UiTestData.Callback("new", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(next, Is.EqualTo(BotState.Wizard));
            Assert.That(wizard.CurrentStep(10)?.Key, Is.EqualTo(WizardStepKey.Title));
        }

        A.CallTo(() => bot.SafeDeleteAsync(100, 50, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.SendTextAsync(100, WizardStepPresenter.PromptHtml(WizardStepKey.Title), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task CancelWizardHandler_CancelsWizardAndReturnsManageEvents()
    {
        var (_, _, bot, wizard, _) = CreateEnv();
        wizard.StartCreate(10);
        var handler = new CancelWizardHandler(wizard, bot);

        var next = await handler.HandleAsync(UiTestData.Callback("cancel", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(next, Is.EqualTo(BotState.ManageEvents));
            Assert.That(wizard.CurrentStep(10), Is.Null);
        }

        A.CallTo(() => bot.SendTextAsync(100, "Отменено.", A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task OpenEditMenuHandler_CoversInvalidNotOwnedAndOwned()
    {
        var (_, repo, bot, wizard, _) = CreateEnv();
        var ev = UiTestData.RestoreEvent(id: 5, ownerId: 10);
        A.CallTo(() => repo.GetByIdAsync(5, A<CancellationToken>._)).Returns(ev);
        A.CallTo(() => repo.GetByIdAsync(99, A<CancellationToken>._)).Returns((Event?)null);
        var handler = new OpenEditMenuHandler(wizard, new EventService(repo), bot, new ScreenHelper(bot));

        var invalid = await handler.HandleAsync(UiTestData.Callback("edit:bad", userId: 10));
        var missing = await handler.HandleAsync(UiTestData.Callback("edit:99", userId: 10));
        var owned = await handler.HandleAsync(UiTestData.Callback("edit:5", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid, Is.Null);
            Assert.That(missing, Is.EqualTo(BotState.ManageEvents));
            Assert.That(owned, Is.EqualTo(BotState.ManageEvents));
        }

        A.CallTo(() => bot.EditTextAsync(100, 50, "Что изменить?",
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "ef:5:title") &&
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "my:5")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task StartEditFieldHandler_CoversInvalidAndValidCallback()
    {
        var (_, repo, bot, wizard, _) = CreateEnv();
        var ev = UiTestData.RestoreEvent(id: 5, ownerId: 10);
        A.CallTo(() => repo.GetByIdAsync(5, A<CancellationToken>._)).Returns(ev);
        var handler = new StartEditFieldHandler(wizard, bot);

        var invalid = await handler.HandleAsync(UiTestData.Callback("ef:5:unknown", userId: 10));
        var valid = await handler.HandleAsync(UiTestData.Callback("ef:5:title", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalid, Is.Null);
            Assert.That(valid, Is.EqualTo(BotState.Wizard));
            Assert.That(wizard.CurrentStep(10)?.Key, Is.EqualTo(WizardStepKey.Title));
        }

        A.CallTo(() => bot.SendTextAsync(100, WizardStepPresenter.PromptHtml(WizardStepKey.Title), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task SelectWizardCategoryAndSkipWizardStep_AdvanceCreateFlow()
    {
        var (_, _, bot, wizard, view) = CreateEnv();
        wizard.StartCreate(10);
        await wizard.ProcessAsync(10, new WizardInput.Text("Встреча"));
        var selectCat = new SelectWizardCategoryHandler(wizard, view, bot);
        var skipStep = new SkipWizardStepHandler(wizard, view, bot);

        var invalidCat = await selectCat.HandleAsync(UiTestData.Callback("ccat:abc", userId: 10));
        var afterCat = await selectCat.HandleAsync(UiTestData.Callback("ccat:0", userId: 10));
        var afterSkip = await skipStep.HandleAsync(UiTestData.Callback("skip", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(invalidCat, Is.Null);
            Assert.That(afterCat, Is.EqualTo(BotState.Wizard));
            Assert.That(afterSkip, Is.EqualTo(BotState.Wizard));
            Assert.That(wizard.CurrentStep(10)?.Key, Is.EqualTo(WizardStepKey.Photo));
        }
    }

    [Test]
    public async Task WizardMessageHandler_HandlesFullCreateFlowValidationAndEdit()
    {
        var (_, repo, bot, wizard, view) = CreateEnv();
        A.CallTo(() => repo.AddAsync(A<Event>._, A<CancellationToken>._)).Returns(42L);
        var msgHandler = new WizardMessageHandler(wizard, view);

        // No active wizard -> null
        Assert.That(await msgHandler.HandleAsync(UiTestData.Message("text", userId: 10)), Is.Null);

        // Create flow
        wizard.StartCreate(10);
        // Invalid title (empty) -> ValidationFailed -> stays in Wizard
        Assert.That(await msgHandler.HandleAsync(UiTestData.Message("   ", userId: 10)), Is.EqualTo(BotState.Wizard));
        // Valid title -> moves to Category (Choice step -> message returns null)
        Assert.That(await msgHandler.HandleAsync(UiTestData.Message("Пикник", userId: 10)), Is.EqualTo(BotState.Wizard));
        Assert.That(await msgHandler.HandleAsync(UiTestData.Message("ignored", userId: 10)), Is.Null);

        // Complete Choice (Category), Date, Photo, Description, People, Group
        await wizard.ProcessAsync(10, new WizardInput.Choice(0));
        await msgHandler.HandleAsync(UiTestData.Message(UiTestData.FutureDate().ToString("dd.MM.yyyy"), userId: 10));
        await msgHandler.HandleAsync(UiTestData.Message(null, userId: 10, photoFileId: "photo_99", hasPhoto: true));
        await msgHandler.HandleAsync(UiTestData.Message("Берём пледы и чай", userId: 10));
        await msgHandler.HandleAsync(UiTestData.Message("8", userId: 10));
        var createdState = await msgHandler.HandleAsync(UiTestData.Message("https://t.me/picnic_chat", userId: 10));

        Assert.That(createdState, Is.EqualTo(BotState.ManageEvents));
        A.CallTo(() => repo.AddAsync(A<Event>._, A<CancellationToken>._)).MustHaveHappenedOnceExactly();

        // Edit flow
        var existing = UiTestData.RestoreEvent(id: 5, ownerId: 10, photoFileId: null);
        A.CallTo(() => repo.GetByIdAsync(5, A<CancellationToken>._)).Returns(existing);
        await wizard.StartEditAsync(10, 5, WizardStepKey.Title);

        var updatedState = await msgHandler.HandleAsync(UiTestData.Message("Новое имя", userId: 10));

        Assert.That(updatedState, Is.EqualTo(BotState.ManageEvents));
        A.CallTo(() => repo.UpdateAsync(existing, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }
}
