using Domain.Entities;
using Domain.Errors;
using Domain.ValueObjects;
using NUnit.Framework;

namespace DomainTests.EntitiesTests;

[TestFixture]
public class EventTests
{
    private EventTitle _title = null!;
    private EventDescription _description = null!;
    private Category _category = null!;
    private PeopleCount _peopleCount = null!;
    private GroupLink _groupLink = null!;
    private EventDate _date = null!;

    [SetUp]
    public void SetUp()
    {
        _title = EventTitle.Create(" тест").Value;
        _description = EventDescription.Create("тест").Value;
        _category = Category.FromIndex(6).Value;
        _peopleCount = PeopleCount.Create("10").Value;
        _groupLink = GroupLink.Create("https://t.me/koga").Value;
        _date = EventDate.Restore(DateOnly.FromDateTime(DateTime.Now).AddDays(10));
    }

    private Event CreateEvent()
    {
        return Event.Create(1, _title, _description, _category, _peopleCount, _date, _groupLink, "photo").Value;
    }

    [Test]
    public void Create_ValidEvent_ReturnsSuccess()
    {
        var result = Event.Create(1, _title, _description, _category, _peopleCount, _date, _groupLink, "photo");
        Assert.That(result.IsSuccess, Is.True);
        var item = result.Value;
        Assert.That(item.Id, Is.EqualTo(0));
        Assert.That(item.OwnerId, Is.EqualTo(1));
        Assert.That(item.Title, Is.EqualTo(_title));
        Assert.That(item.Description, Is.EqualTo(_description));
        Assert.That(item.Category, Is.EqualTo(_category));
        Assert.That(item.PeopleCount, Is.EqualTo(_peopleCount));
        Assert.That(item.Date, Is.EqualTo(_date));
        Assert.That(item.GroupLink, Is.EqualTo(_groupLink));
        Assert.That(item.PhotoFileId, Is.EqualTo("photo"));
    }

    [TestCase(0)]
    [TestCase(-1)]
    public void Create_InvalidOwnerId_ReturnsFailure(long ownerId)
    {
        var result = Event.Create(ownerId, _title, _description, _category, _peopleCount, _date, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidOwnerId));
    }
    [Test]
    public void Create_NullTitle_ReturnsFailure()
    {
        var result = Event.Create(1, null!, _description, _category, _peopleCount, _date, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidTitle));
    }

    [Test]
    public void Create_NullDescription_ReturnsFailure()
    {
        var result = Event.Create(1, _title, null!, _category, _peopleCount, _date, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDescription));
    }

    [Test]
    public void Create_NullCategory_ReturnsFailure()
    {
        var result = Event.Create(1, _title, _description, null!, _peopleCount, _date, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidCategory));
    }

    [Test]
    public void Create_NullPeopleCount_ReturnsFailure()
    {
        var result = Event.Create(1, _title, _description, _category, null!, _date, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidPeopleCount));
    }

    [Test]
    public void Create_NullGroupLink_ReturnsFailure()
    {
        var result = Event.Create(1, _title, _description, _category, _peopleCount, _date, null!, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.GroupLinkRequired));
    }

    [Test]
    public void Create_WithoutDateAndPhoto_ReturnsSuccess()
    {
        var result = Event.Create(1, _title, _description, _category, _peopleCount, null, _groupLink, null);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Date, Is.Null);
        Assert.That(result.Value.PhotoFileId, Is.Null);
    }

    [Test]
    public void Create_PastDate_ReturnsFailure()
    {
        var pastDate = EventDate.Restore(DateOnly.FromDateTime(DateTime.Now).AddDays(-1));
        var result = Event.Create(1, _title, _description, _category, _peopleCount, pastDate, _groupLink, null);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.DateInPast));
    }
    

    [Test]
    public void ChangeTitle_ValidTitle_UpdatesTitle()
    {
        var item = CreateEvent();
        var newTitle = EventTitle.Create("тесты").Value;
        var result = item.ChangeTitle(newTitle);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.Title, Is.EqualTo(newTitle));
    }

    [Test]
    public void ChangeTitle_NullTitle_KeepsPreviousTitle()
    {
        var item = CreateEvent();
        var result = item.ChangeTitle(null!);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidTitle));
        Assert.That(item.Title, Is.EqualTo(_title));
    }

    [Test]
    public void ChangeDescription_ValidDescription_UpdatesDescription()
    {
        var item = CreateEvent();
        var newDescription = EventDescription.Create("тысттыыыы").Value;
        var result = item.ChangeDescription(newDescription);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.Description, Is.EqualTo(newDescription));
    }

    [Test]
    public void ChangeDescription_NullDescription_KeepsPreviousDescription()
    {
        var item = CreateEvent();
        var result = item.ChangeDescription(null!);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidDescription));
        Assert.That(item.Description, Is.EqualTo(_description));
    }

    [Test]
    public void ChangeCategory_ValidCategory_UpdatesCategory()
    {
        var item = CreateEvent();
        var newCategory = Category.FromName("Музыка").Value;
        var result = item.ChangeCategory(newCategory);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.Category, Is.EqualTo(newCategory));
    }

    [Test]
    public void ChangeCategory_NullCategory_KeepsPreviousCategory()
    {
        var item = CreateEvent();
        var result = item.ChangeCategory(null!);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidCategory));
        Assert.That(item.Category, Is.EqualTo(_category));
    }

    [TestCase("2", 2)]
    [TestCase("30", 30)]
    public void ChangePeopleCount_ValidCount_UpdatesCount(string raw, int expectedCount)
    {
        var item = CreateEvent();
        var newCount = PeopleCount.Create(raw).Value;
        var result = item.ChangePeopleCount(newCount);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.PeopleCount.Value, Is.EqualTo(expectedCount));
    }

    [Test]
    public void ChangePeopleCount_NullCount_KeepsPreviousCount()
    {
        var item = CreateEvent();
        var result = item.ChangePeopleCount(null!);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.InvalidPeopleCount));
        Assert.That(item.PeopleCount, Is.EqualTo(_peopleCount));
    }

    [Test]
    public void ChangeGroupLink_ValidLink_UpdatesLink()
    {
        var item = CreateEvent();
        var newLink = GroupLink.Create("https://t.me/newgroup").Value;
        var result = item.ChangeGroupLink(newLink);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.GroupLink, Is.EqualTo(newLink));
    }

    [Test]
    public void ChangeGroupLink_NullLink_KeepsPreviousLink()
    {
        var item = CreateEvent();
        var result = item.ChangeGroupLink(null!);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.GroupLinkRequired));
        Assert.That(item.GroupLink, Is.EqualTo(_groupLink));
    }

    [TestCase("Anapa2007")]
    [TestCase(null)]
    public void ChangePhotoFileId_UpdatesPhoto(string? newPhoto)
    {
        var item = CreateEvent();
        item.ChangePhotoFileId(newPhoto);
        Assert.That(item.PhotoFileId, Is.EqualTo(newPhoto));
    }

    [Test]
    public void ChangePhotoFileId_WithoutPhoto_AddsPhoto()
    {
        var item = Event.Create(123, _title, _description, _category, _peopleCount, _date, _groupLink, null).Value;
        item.ChangePhotoFileId("Anapa2007");
        Assert.That(item.PhotoFileId, Is.EqualTo("Anapa2007"));
    }

    [Test]
    public void ChangeDate_FutureDate_UpdatesDate()
    {
        var item = CreateEvent();
        var newDate = EventDate.Restore(_date.Value.AddDays(5));
        var result = item.ChangeDate(newDate);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.Date, Is.EqualTo(newDate));
    }

    [Test]
    public void ChangeDate_PastDate_KeepsPreviousDate()
    {
        var item = CreateEvent();
        var pastDate = EventDate.Restore(DateOnly.FromDateTime(DateTime.Now).AddDays(-1));
        var result = item.ChangeDate(pastDate);
        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.DateInPast));
        Assert.That(item.Date, Is.EqualTo(_date));
    }

    [Test]
    public void ChangeDate_NullDate_RemovesDate()
    {
        var item = CreateEvent();
        var result = item.ChangeDate(null);
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(item.Date, Is.Null);
    }

    [TestCase(1, true)]
    [TestCase(52, false)]
    [TestCase(0, false)]
    [TestCase(-1, false)]
    public void IsOwnedBy_ReturnsExpectedResult(long userId, bool expected)
    {
        var item = CreateEvent();
        var result = item.IsOwnedBy(userId);
        Assert.That(result, Is.EqualTo(expected));
    }
}