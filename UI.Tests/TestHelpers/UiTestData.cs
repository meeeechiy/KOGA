using System.Globalization;
using Application.Metrics;
using Application.Repositories;
using Application.Sessions;
using Application.Wizard;
using Application.Wizard.WizardSteps;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure;

namespace UI.Tests.TestHelpers;

internal sealed class FakeStateStore : IStateStore
{
    private readonly Dictionary<long, UserSession> _sessions = new();

    public UserSession GetOrCreate(long userId)
    {
        if (!_sessions.TryGetValue(userId, out var session))
        {
            session = new UserSession();
            _sessions[userId] = session;
        }

        return session;
    }

    public void ClearAll(long userId)
    {
        if (_sessions.TryGetValue(userId, out var session))
            session.ClearAll();
    }
}

internal static class UiTestData
{
    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public static DateOnly FutureDate(int daysAhead = 7) => Today.AddDays(daysAhead);

    public static EventTitle Title(string value = "Волейбол") =>
        EventTitle.Create(value).Value;

    public static EventDescription Description(string value = "Играем в зале") =>
        EventDescription.Create(value).Value;

    public static Category CategoryAt(int index = 0) =>
        Category.FromIndex(index).Value;

    public static PeopleCount People(int count = 10) =>
        PeopleCount.Create(count.ToString(CultureInfo.InvariantCulture)).Value;

    public static EventDate FutureEventDate(int daysAhead = 7) =>
        EventDate.Restore(FutureDate(daysAhead));

    public static GroupLink Group(string value = "https://t.me/koga_test_group") =>
        GroupLink.Create(value).Value;

    public static Event RestoreEvent(
        long id = 1,
        long ownerId = 10,
        string title = "Волейбол",
        string description = "Играем в зале",
        int categoryIndex = 0,
        int peopleCount = 10,
        EventDate? date = null,
        string groupLink = "https://t.me/koga_test_group",
        string? photoFileId = "photo_1",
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

    public static IncomingCallback Callback(
        string data,
        long userId = 10,
        long chatId = 100,
        int messageId = 50,
        bool messageHasPhoto = false,
        string callbackId = "cb-1") =>
        new(callbackId, chatId, userId, messageId, messageHasPhoto, data);

    public static IncomingMessage Message(
        string? text = "hello",
        long userId = 10,
        long chatId = 100,
        int messageId = 51,
        string? photoFileId = null,
        bool hasPhoto = false) =>
        new(chatId, userId, messageId, text, photoFileId, hasPhoto);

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

    public static WizardEngine CreateWizardEngine(
        IStateStore states,
        IEventRepository events,
        IMetricsTracker? metrics = null) =>
        new(AllWizardSteps(), states, events, metrics);

    public static IReadOnlyList<BotButton> FlattenButtons(BotKeyboard kb) =>
        kb.Rows.SelectMany(r => r).ToList();
}
