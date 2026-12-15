using Application.Metrics;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public sealed class EfMetricsReader(
    IDbContextFactory<KogaDbContext> dbFactory,
    TimeProvider timeProvider) : IMetricsReader
{
    private static readonly TimeSpan MoscowOffset = TimeSpan.FromHours(3);

    public async Task<MetricsSummary> GetSummaryAsync(MetricsPeriod period, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;

        DateTime? periodFromUtc = period switch
        {
            MetricsPeriod.Last7Days => nowUtc.AddDays(-7),
            MetricsPeriod.Last30Days => nowUtc.AddDays(-30),
            MetricsPeriod.AllTime => null,
            _ => throw new ArgumentOutOfRangeException(nameof(period), period, null)
        };

        var baseQuery = db.AnalyticsEvents.AsNoTracking();
        var periodQuery = periodFromUtc is { } from
            ? baseQuery.Where(e => e.CreatedAtUtc >= from)
            : baseQuery;

        var activeUsers = await periodQuery
            .Select(e => e.UserId)
            .Distinct()
            .CountAsync(ct);

        var eventsCreated = await periodQuery
            .CountAsync(e => e.EventType == MetricEventType.EventCreated, ct);

        var cardsViewed = await periodQuery
            .CountAsync(e => e.EventType == MetricEventType.CardViewed, ct);

        var cardsLiked = await periodQuery
            .CountAsync(e => e.EventType == MetricEventType.CardLiked, ct);

        var cardsDisliked = await periodQuery
            .CountAsync(e => e.EventType == MetricEventType.CardDisliked, ct);

        var joins = await periodQuery
            .Where(e => e.EventType == MetricEventType.JoinClicked)
            .Select(e => new { e.UserId, e.EntityId })
            .ToListAsync(ct);

        var totalJoinClicks = joins.Count;
        var uniqueJoinPairs = joins
            .Where(j => j.EntityId.HasValue)
            .Select(j => (j.UserId, j.EntityId!.Value))
            .Distinct()
            .Count();
        var uniqueJoinUsers = joins
            .Select(j => j.UserId)
            .Distinct()
            .Count();

        var userTimestamps = await periodQuery
            .Select(e => new { e.UserId, e.CreatedAtUtc })
            .ToListAsync(ct);

        var returningUsers = userTimestamps
            .GroupBy(x => x.UserId)
            .Count(g => g
                .Select(x => DateOnly.FromDateTime(
                    DateTime.SpecifyKind(x.CreatedAtUtc, DateTimeKind.Utc) + MoscowOffset))
                .Distinct()
                .Take(2)
                .Count() >= 2);

        return new MetricsSummary(
            Period: period,
            ActiveUsers: activeUsers,
            ReturningUsers: returningUsers,
            EventsCreated: eventsCreated,
            CardsViewed: cardsViewed,
            CardsLiked: cardsLiked,
            CardsDisliked: cardsDisliked,
            TotalJoinClicks: totalJoinClicks,
            UniqueJoinPairs: uniqueJoinPairs,
            UniqueJoinUsers: uniqueJoinUsers);
    }
}
