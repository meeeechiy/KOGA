using Application.Wizard;
using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class BotStateMachineTests
{
    [Test]
    public void GetState_ForNewUser_ReturnsMainMenu()
    {
        var store = new FakeStateStore();
        var sm = new BotStateMachine(store);

        Assert.That(sm.GetState(42), Is.EqualTo(BotState.MainMenu));
    }

    [Test]
    public void TransitionTo_SameState_DoesNotClearWizardOrCategories()
    {
        var store = new FakeStateStore();
        var session = store.GetOrCreate(10);
        session.Categories.Toggle(UiTestData.CategoryAt(0));
        session.StartWizard(new CreateWizardSession(WizardStepKey.Title));
        var sm = new BotStateMachine(store);

        sm.TransitionTo(10, BotState.Wizard);
        sm.TransitionTo(10, BotState.Wizard);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sm.GetState(10), Is.EqualTo(BotState.Wizard));
            Assert.That(session.Wizard, Is.Not.Null);
            Assert.That(session.Categories.Chosen, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public void TransitionTo_LeavingWizardToNonMainMenu_ClearsWizardButKeepsCategories()
    {
        var store = new FakeStateStore();
        var session = store.GetOrCreate(10);
        session.Categories.Toggle(UiTestData.CategoryAt(0));
        session.StartWizard(new CreateWizardSession(WizardStepKey.Title));
        var sm = new BotStateMachine(store);

        sm.TransitionTo(10, BotState.Wizard);
        sm.TransitionTo(10, BotState.ManageEvents);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sm.GetState(10), Is.EqualTo(BotState.ManageEvents));
            Assert.That(session.Wizard, Is.Null);
            Assert.That(session.Categories.Chosen, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public void TransitionTo_MainMenu_ClearsAllSessionState()
    {
        var store = new FakeStateStore();
        var session = store.GetOrCreate(10);
        session.Categories.Toggle(UiTestData.CategoryAt(0));
        session.StartFeed([1, 2, 3]);
        var sm = new BotStateMachine(store);

        sm.TransitionTo(10, BotState.Feed);
        sm.TransitionTo(10, BotState.MainMenu);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sm.GetState(10), Is.EqualTo(BotState.MainMenu));
            Assert.That(session.Categories.IsEmpty, Is.True);
            Assert.That(session.Feed, Is.Null);
            Assert.That(session.Wizard, Is.Null);
        }
    }

    [Test]
    public void Reset_ClearsAllSessionStateAndSetsMainMenu()
    {
        var store = new FakeStateStore();
        var session = store.GetOrCreate(10);
        session.Categories.Toggle(UiTestData.CategoryAt(0));
        session.StartWizard(new CreateWizardSession(WizardStepKey.Title));
        var sm = new BotStateMachine(store);
        sm.TransitionTo(10, BotState.Wizard);

        sm.Reset(10);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sm.GetState(10), Is.EqualTo(BotState.MainMenu));
            Assert.That(session.Wizard, Is.Null);
            Assert.That(session.Categories.IsEmpty, Is.True);
        }
    }

    [Test]
    public void States_AreIsolatedBetweenUsers()
    {
        var sm = new BotStateMachine(new FakeStateStore());

        sm.TransitionTo(1, BotState.Wizard);
        sm.TransitionTo(2, BotState.Favorites);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sm.GetState(1), Is.EqualTo(BotState.Wizard));
            Assert.That(sm.GetState(2), Is.EqualTo(BotState.Favorites));
            Assert.That(sm.GetState(3), Is.EqualTo(BotState.MainMenu));
        }
    }
}
