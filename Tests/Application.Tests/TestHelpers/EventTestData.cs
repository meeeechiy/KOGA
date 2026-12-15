using System.Globalization;
using Application.Wizard;
using Application.Wizard.WizardSteps;
using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Tests.TestHelpers;

public static class EventTestData
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static DateOnly FutureDate(int daysAhead = 7) => Today.AddDays(daysAhead);

    public static DateOnly PastDate(int daysAgo = 7) => Today.AddDays(-daysAgo);

    public static string FormatDate(DateOnly date, string format = "dd.MM.yyyy") =>
        date.ToString(format, CultureInfo.InvariantCulture);

    public static EventTitle Title(string value = "Спорт") =>
        EventTitle.Create(value).Value;

    public static EventDescription Description(string value = "Волейбол") =>
        EventDescription.Create(value).Value;

    public static Category CategoryAt(int index = 0) =>
        Category.FromIndex(index).Value;

    public static PeopleCount People(int count = 6) =>
        PeopleCount.Create(count.ToString(CultureInfo.InvariantCulture)).Value;

    public static EventDate FutureEventDate(int daysAhead = 7) =>
        EventDate.Restore(FutureDate(daysAhead));

    public static EventDate PastEventDate(int daysAgo = 7) =>
        EventDate.Restore(PastDate(daysAgo));

    public static GroupLink Group(string value = "https://t.me/koga_test_group") =>
        GroupLink.Create(value).Value;

    public static Event RestoreEvent(
        long id = 1,
        long ownerId = 100,
        string title = "Спорт",
        string description = "Волейбол",
        int categoryIndex = 0,
        int peopleCount = 12,
        EventDate? date = null,
        string groupLink = "https://t.me/koga_test_group",
        string? photoFileId = "photo_file_1",
        bool includeDefaultDate = true)
    {
        var effectiveDate = date ?? (includeDefaultDate ? FutureEventDate() : null);

        return Event.Restore(
            id,
            ownerId,
            Title(title),
            Description(description),
            CategoryAt(categoryIndex),
            People(peopleCount),
            effectiveDate,
            Group(groupLink),
            photoFileId).Value;
    }

    public static IWizardStep[] AllWizardSteps() =>
    [
        new TitleStep(),
        new CategoryStep(),
        new DateStep(),
        new PhotoStep(),
        new DescriptionStep(),
        new PeopleStep(),
        new GroupStep()
    ];
}
