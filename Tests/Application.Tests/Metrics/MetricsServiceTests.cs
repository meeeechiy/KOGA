using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Application.Tests.TestHelpers;
using Application.Wizard;
using Domain.Entities;
using FakeItEasy;

namespace Application.Tests.Metrics;

[TestFixture]
public sealed class MetricsServiceTests
{
    private IMetricsTracker _tracker = null!;
    private IMetricsReader _reader = null!;
    private FakeStateStore _states = null!;
    private MutableTimeProvider _clock = null!;
    private MetricsService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _tracker = A.Fake<IMetricsTracker>();
        _reader = A.Fake<IMetricsReader>();
        _states = new FakeStateStore();
        _clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
        _sut = new MetricsService(_tracker, _reader, _states, _clock);
    }

    [Test]
    public async Task TrackActivityAsync_TracksOncePerMoscowCalendarDay()
    {
        // 20:30 UTC = 23:30 MSK (13 Dec)
        _clock.UtcNow = new DateTimeOffset(2026, 12, 13, 20, 30, 0, TimeSpan.Zero);
        await _sut.TrackActivityAsync(10L);
        await _sut.TrackActivityAsync(10L);

        // Even after ClearAll on the same day, still does not spam duplicate Activity
        _states.ClearAll(10L);
        await _sut.TrackActivityAsync(10L);

        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.Activity, null, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();

        // 21:30 UTC = 00:30 MSK (14 Dec -> new Moscow calendar day)
        _clock.UtcNow = new DateTimeOffset(2026, 12, 13, 21, 30, 0, TimeSpan.Zero);
        await _sut.TrackActivityAsync(10L);

        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.Activity, null, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedTwiceExactly();
    }

    [Test]
    public async Task TrackJoinClickAsync_ForwardsArguments()
    {
        using var cts = new CancellationTokenSource();

        await _sut.TrackJoinClickAsync(10L, 42L, "feed", cts.Token);

        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.JoinClicked, 42L, "feed", cts.Token))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task GetSummaryAsync_DelegatesToReader()
    {
        using var cts = new CancellationTokenSource();
        var expected = new MetricsSummary(
            MetricsPeriod.Last7Days, 10, 4, 5, 40, 12, 20, 7, 6, 5);
        A.CallTo(() => _reader.GetSummaryAsync(MetricsPeriod.Last7Days, cts.Token)).Returns(expected);

        var actual = await _sut.GetSummaryAsync(MetricsPeriod.Last7Days, cts.Token);

        Assert.That(actual, Is.SameAs(expected));
    }

    [Test]
    public void MetricsSummary_DerivedProperties_CalculateCorrectlyAndHandleZeros()
    {
        var nonEmpty = new MetricsSummary(
            MetricsPeriod.Last7Days,
            ActiveUsers: 4,
            ReturningUsers: 1,
            EventsCreated: 2,
            CardsViewed: 10,
            CardsLiked: 3,
            CardsDisliked: 4,
            TotalJoinClicks: 2,
            UniqueJoinPairs: 2,
            UniqueJoinUsers: 2);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nonEmpty.AvgCardsPerActiveUser, Is.EqualTo(2.5));
            Assert.That(nonEmpty.ReturningUsersPercent, Is.EqualTo(25.0));
        }

        var empty = new MetricsSummary(MetricsPeriod.AllTime, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(empty.AvgCardsPerActiveUser, Is.EqualTo(0.0));
            Assert.That(empty.ReturningUsersPercent, Is.EqualTo(0.0));
        }
    }

    [Test]
    public async Task FeedService_TracksFeedStartViewsAndVotes_WithoutDoubleCountingCurrentOrUndo()
    {
        var events = A.Fake<IEventRepository>();
        var interactions = A.Fake<IInteractionRepository>();
        var feed = new FeedService(events, interactions, _states, _tracker);

        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        feed.ToggleCategory(10L, 0);
        A.CallTo(() => events.GetFeedIdsAsync(10L, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns([1L, 2L]);
        A.CallTo(() => events.GetByIdAsync(1L, A<CancellationToken>.Ignored)).Returns(ev1);
        A.CallTo(() => events.GetByIdAsync(2L, A<CancellationToken>.Ignored)).Returns(ev2);

        await feed.StartFeedAsync(10L);      // CardViewed(1)
        await feed.CurrentAsync(10L);        // should NOT track extra view
        await feed.VoteAsync(10L, false);    // CardDisliked(1) + CardViewed(2)
        await feed.UndoDislikeAsync(10L);    // should NOT track extra view
        await feed.VoteAsync(10L, true);     // CardLiked(1) + CardViewed(2)

        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.CardViewed, 1L, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.CardViewed, 2L, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedTwiceExactly();
        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.CardDisliked, 1L, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.CardLiked, 1L, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task WizardEngine_TracksEventCreatedWithReturnedId()
    {
        var events = A.Fake<IEventRepository>();
        A.CallTo(() => events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).Returns(777L);
        var engine = new WizardEngine(EventTestData.AllWizardSteps(), _states, events, _tracker);

        engine.StartCreate(10L);
        await engine.ProcessAsync(10L, new WizardInput.Text("Встреча"));
        await engine.ProcessAsync(10L, new WizardInput.Choice(0));
        await engine.ProcessAsync(10L, new WizardInput.Skip());
        await engine.ProcessAsync(10L, new WizardInput.Skip());
        await engine.ProcessAsync(10L, new WizardInput.Text("Описание"));
        await engine.ProcessAsync(10L, new WizardInput.Text("5"));
        var outcome = await engine.ProcessAsync(10L, new WizardInput.Text("https://t.me/test_group"));

        Assert.That(outcome, Is.EqualTo(new WizardOutcome.Created()));
        A.CallTo(() => _tracker.TrackAsync(10L, MetricEventType.EventCreated, 777L, null, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
