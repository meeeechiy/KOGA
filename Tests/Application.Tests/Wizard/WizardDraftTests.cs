using Application.Tests.TestHelpers;
using Application.Wizard;
using Domain.Errors;

namespace Application.Tests.Wizard;

[TestFixture]
public sealed class WizardDraftTests
{
    [Test]
    public void RequiredSetters_WithNull_ThrowArgumentNullException()
    {
        var draft = new WizardDraft();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(() => draft.SetTitle(null!), Throws.ArgumentNullException);
            Assert.That(() => draft.SetCategory(null!), Throws.ArgumentNullException);
            Assert.That(() => draft.SetDescription(null!), Throws.ArgumentNullException);
            Assert.That(() => draft.SetPeople(null!), Throws.ArgumentNullException);
            Assert.That(() => draft.SetGroupLink(null!), Throws.ArgumentNullException);
        }
    }

    [TestCase("Title")]
    [TestCase("Category")]
    [TestCase("Description")]
    [TestCase("People")]
    [TestCase("GroupLink")]
    public void BuildEvent_WhenAnyRequiredFieldMissing_FailsWithIncompleteDraft(string missingField)
    {
        var draft = new WizardDraft();

        if (missingField != "Title") draft.SetTitle(EventTestData.Title());
        if (missingField != "Category") draft.SetCategory(EventTestData.CategoryAt(0));
        if (missingField != "Description") draft.SetDescription(EventTestData.Description());
        if (missingField != "People") draft.SetPeople(EventTestData.People(5));
        if (missingField != "GroupLink") draft.SetGroupLink(EventTestData.Group());

        var result = draft.BuildEvent(100L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(WizardErrors.IncompleteDraft));
    }

    [Test]
    public void BuildEvent_WithOnlyRequiredFields_ReturnsValidEventWithNullOptionalFields()
    {
        var draft = CreateValidDraft();

        var result = draft.BuildEvent(100L);

        Assert.That(result.IsSuccess, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Id, Is.EqualTo(0L));
            Assert.That(result.Value.OwnerId, Is.EqualTo(100L));
            Assert.That(result.Value.Title.Value, Is.EqualTo("Спорт"));
            Assert.That(result.Value.Category, Is.EqualTo(EventTestData.CategoryAt(0)));
            Assert.That(result.Value.Description.Value, Is.EqualTo("Волейбол"));
            Assert.That(result.Value.PeopleCount.Value, Is.EqualTo(12));
            Assert.That(result.Value.GroupLink?.Value, Is.EqualTo("https://t.me/koga_test_group"));
            Assert.That(result.Value.Date, Is.Null);
            Assert.That(result.Value.PhotoFileId, Is.Null);
        }
    }

    [Test]
    public void BuildEvent_WithAllFields_PopulatesOptionalDateAndPhoto()
    {
        var draft = CreateValidDraft();
        var futureDate = EventTestData.FutureEventDate(10);
        draft.SetDate(futureDate);
        draft.SetPhoto("photo_abc");

        var result = draft.BuildEvent(100L);

        Assert.That(result.IsSuccess, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Date, Is.EqualTo(futureDate));
            Assert.That(result.Value.PhotoFileId, Is.EqualTo("photo_abc"));
        }
    }

    [Test]
    public void BuildEvent_AfterClearingOptionalDateAndPhoto_SetsThemToNull()
    {
        var draft = CreateValidDraft();
        draft.SetDate(EventTestData.FutureEventDate());
        draft.SetPhoto("photo_abc");

        draft.SetDate(null);
        draft.SetPhoto(null);

        var result = draft.BuildEvent(100L);

        Assert.That(result.IsSuccess, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Date, Is.Null);
            Assert.That(result.Value.PhotoFileId, Is.Null);
        }
    }

    [TestCase(0L)]
    [TestCase(-10L)]
    public void BuildEvent_WithInvalidOwnerId_FailsWithInvalidOwnerId(long invalidOwnerId)
    {
        var draft = CreateValidDraft();

        var result = draft.BuildEvent(invalidOwnerId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidOwnerId));
    }

    [Test]
    public void BuildEvent_WithPastDate_FailsWithDateInPast()
    {
        var draft = CreateValidDraft();
        draft.SetDate(EventTestData.PastEventDate(1));

        var result = draft.BuildEvent(100L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.DateInPast));
    }

    private static WizardDraft CreateValidDraft()
    {
        var draft = new WizardDraft();
        draft.SetTitle(EventTestData.Title());
        draft.SetCategory(EventTestData.CategoryAt(0));
        draft.SetDescription(EventTestData.Description());
        draft.SetPeople(EventTestData.People(12));
        draft.SetGroupLink(EventTestData.Group());
        return draft;
    }
}
