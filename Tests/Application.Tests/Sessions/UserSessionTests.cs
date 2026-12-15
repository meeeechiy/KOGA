using Application.Sessions;
using Application.Tests.TestHelpers;
using Application.Wizard;

namespace Application.Tests.Sessions;

[TestFixture]
public sealed class UserSessionTests
{
    [Test]
    public void NewSession_HasEmptyState()
    {
        var session = new UserSession();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Wizard, Is.Null);
            Assert.That(session.Feed, Is.Null);
            Assert.That(session.Categories.IsEmpty, Is.True);
        }
    }

    [Test]
    public void StartWizard_SetsAndReplacesWizardWithoutTouchingFeedOrCategories()
    {
        var session = new UserSession();
        var cat = EventTestData.CategoryAt(0);
        session.Categories.Toggle(cat);
        session.StartFeed([1, 2]);

        var create = new CreateWizardSession(WizardStepKey.Title);
        session.StartWizard(create);
        Assert.That(session.Wizard, Is.SameAs(create));

        var edit = new EditWizardSession(42, WizardStepKey.Date);
        session.StartWizard(edit);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Wizard, Is.SameAs(edit));
            Assert.That(session.Categories.Chosen, Does.Contain(cat));
            Assert.That(session.Feed?.CurrentId, Is.EqualTo(1));
        }
    }

    [Test]
    public void ClearWizard_ClearsOnlyWizard()
    {
        var session = new UserSession();
        var cat = EventTestData.CategoryAt(1);
        session.Categories.Toggle(cat);
        session.StartFeed([10]);
        session.StartWizard(new CreateWizardSession(WizardStepKey.Title));

        session.ClearWizard();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Wizard, Is.Null);
            Assert.That(session.Categories.Chosen, Does.Contain(cat));
            Assert.That(session.Feed?.CurrentId, Is.EqualTo(10));
        }
    }

    [Test]
    public void StartFeed_ReplacesExistingFeedWithoutTouchingWizardOrCategories()
    {
        var session = new UserSession();
        var cat = EventTestData.CategoryAt(2);
        var wizard = new CreateWizardSession(WizardStepKey.Title);
        session.Categories.Toggle(cat);
        session.StartWizard(wizard);
        session.StartFeed([1, 2]);

        session.StartFeed([99]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Feed?.CurrentId, Is.EqualTo(99));
            Assert.That(session.Wizard, Is.SameAs(wizard));
            Assert.That(session.Categories.Chosen, Does.Contain(cat));
        }
    }

    [Test]
    public void ClearAll_ResetsWizardCategoriesAndFeed()
    {
        var session = new UserSession();
        session.Categories.Toggle(EventTestData.CategoryAt(0));
        session.StartFeed([1, 2, 3]);
        session.StartWizard(new CreateWizardSession(WizardStepKey.Title));

        session.ClearAll();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Wizard, Is.Null);
            Assert.That(session.Feed, Is.Null);
            Assert.That(session.Categories.IsEmpty, Is.True);
        }
    }
}
