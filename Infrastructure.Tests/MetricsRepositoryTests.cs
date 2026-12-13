using Application.Metrics;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Infrastructure.Tests;

[TestFixture]
public sealed class MetricsRepositoryTests
{
    [Test]
    public async Task GetSummaryAsync_AggregatesAllMetricsAcrossPeriodsAndSurvivesEventDeletion()
    {
        await using var test = new TestDatabase();
        await test.InitializeAsync();

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
        var tracker = new EfMetricsTracker(test.Db, clock, NullLogger<EfMetricsTracker>.Instance);
        var reader = new EfMetricsReader(test.Db, clock);
        var eventRepo = new EventRepository(test.Db);

        // 15 days ago (outside 7d, inside 30d & all-time)
        clock.UtcNow = new DateTimeOffset(2026, 11, 28, 10, 0, 0, TimeSpan.Zero);
        await tracker.TrackAsync(1L, MetricEventType.Activity);
        await tracker.TrackAsync(1L, MetricEventType.EventCreated, 100L);

        // 2 days ago (inside 7d)
        clock.UtcNow = new DateTimeOffset(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
        var ev = Event.Create(
            1L,
            EventTitle.Create("Волейбол").Value,
            EventDescription.Create("Играем в зале").Value,
            Category.FromName("Спорт").Value,
            PeopleCount.Create("10").Value,
            null,
            GroupLink.Create("https://t.me/volley_test").Value,
            null).Value;
        var eventId = await eventRepo.AddAsync(ev);
        await tracker.TrackAsync(1L, MetricEventType.EventCreated, eventId);

        // User 2 views 3 cards, likes 1, dislikes 1, joins twice on same event
        await tracker.TrackAsync(2L, MetricEventType.CardViewed, eventId);
        await tracker.TrackAsync(2L, MetricEventType.CardViewed, 200L);
        await tracker.TrackAsync(2L, MetricEventType.CardViewed, 201L);
        await tracker.TrackAsync(2L, MetricEventType.CardLiked, eventId);
        await tracker.TrackAsync(2L, MetricEventType.CardDisliked, 200L);
        await tracker.TrackAsync(2L, MetricEventType.JoinClicked, eventId, "feed");
        await tracker.TrackAsync(2L, MetricEventType.JoinClicked, eventId, "favorites");

        // User 3 joins the same event once
        await tracker.TrackAsync(3L, MetricEventType.JoinClicked, eventId, "feed");

        // Deleting the event must NOT erase analytics history
        await eventRepo.DeleteAsync(eventId);

        // Today (now)
        clock.UtcNow = new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

        var last7 = await reader.GetSummaryAsync(MetricsPeriod.Last7Days);
        var last30 = await reader.GetSummaryAsync(MetricsPeriod.Last30Days);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(last7.ActiveUsers, Is.EqualTo(3));
            Assert.That(last7.EventsCreated, Is.EqualTo(1));
            Assert.That(last7.CardsViewed, Is.EqualTo(3));
            Assert.That(last7.CardsLiked, Is.EqualTo(1));
            Assert.That(last7.CardsDisliked, Is.EqualTo(1));
            Assert.That(last7.TotalJoinClicks, Is.EqualTo(3));
            Assert.That(last7.UniqueJoinPairs, Is.EqualTo(2));
            Assert.That(last7.UniqueJoinUsers, Is.EqualTo(2));
            Assert.That(last7.AvgCardsPerActiveUser, Is.EqualTo(1.0));

            Assert.That(last30.EventsCreated, Is.EqualTo(2));
            Assert.That(last30.ReturningUsers, Is.EqualTo(1)); // User 1 was active on Nov 28 & Dec 11
        }
    }

    [Test]
    public async Task GetSummaryAsync_ReturningUsers_UsesMoscowCalendarDays()
    {
        await using var test = new TestDatabase();
        await test.InitializeAsync();

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
        var tracker = new EfMetricsTracker(test.Db, clock, NullLogger<EfMetricsTracker>.Instance);
        var reader = new EfMetricsReader(test.Db, clock);

        // User 10: 20:30 UTC (23:30 MSK Dec 12) and 21:30 UTC (00:30 MSK Dec 13) -> 2 different Moscow days!
        clock.UtcNow = new DateTimeOffset(2026, 12, 12, 20, 30, 0, TimeSpan.Zero);
        await tracker.TrackAsync(10L, MetricEventType.Activity);
        clock.UtcNow = new DateTimeOffset(2026, 12, 12, 21, 30, 0, TimeSpan.Zero);
        await tracker.TrackAsync(10L, MetricEventType.Activity);

        // User 20: twice on same Moscow day (05:00 UTC = 08:00 MSK and 18:00 UTC = 21:00 MSK Dec 13) -> NOT returning
        clock.UtcNow = new DateTimeOffset(2026, 12, 13, 5, 0, 0, TimeSpan.Zero);
        await tracker.TrackAsync(20L, MetricEventType.Activity);
        clock.UtcNow = new DateTimeOffset(2026, 12, 13, 18, 0, 0, TimeSpan.Zero);
        await tracker.TrackAsync(20L, MetricEventType.Activity);

        clock.UtcNow = new DateTimeOffset(2026, 12, 13, 20, 0, 0, TimeSpan.Zero);
        var summary = await reader.GetSummaryAsync(MetricsPeriod.Last7Days);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(summary.ActiveUsers, Is.EqualTo(2));
            Assert.That(summary.ReturningUsers, Is.EqualTo(1));
            Assert.That(summary.ReturningUsersPercent, Is.EqualTo(50.0));
        }
    }

    [Test]
    public async Task EfMetricsTracker_WhenDatabaseUnavailable_DoesNotThrowAndDetachesEntry()
    {
        await using var test = new TestDatabase();
        await test.InitializeAsync();
        await test.Db.Database.ExecuteSqlRawAsync("DROP TABLE analytics_events;");

        var clock = new MutableTimeProvider(new DateTimeOffset(2026, 12, 13, 12, 0, 0, TimeSpan.Zero));
        var tracker = new EfMetricsTracker(test.Db, clock, NullLogger<EfMetricsTracker>.Instance);

        Assert.DoesNotThrowAsync(async () => await tracker.TrackAsync(10L, MetricEventType.Activity));
        Assert.That(test.Db.ChangeTracker.Entries(), Is.Empty);
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
