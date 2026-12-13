using Application.Sessions;

namespace Application.Metrics;

public sealed class MetricsService(
    IMetricsTracker tracker,
    IMetricsReader reader,
    IStateStore states,
    TimeProvider? timeProvider = null)
{
    private static readonly TimeSpan MoscowOffset = TimeSpan.FromHours(3);
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public Task TrackActivityAsync(long userId, CancellationToken ct = default)
    {
        var moscowToday = DateOnly.FromDateTime(_timeProvider.GetUtcNow().ToOffset(MoscowOffset).DateTime);
        var session = states.GetOrCreate(userId);
        if (!session.TryMarkActivityForDay(moscowToday))
            return Task.CompletedTask;

        return tracker.TrackAsync(userId, MetricEventType.Activity, ct: ct);
    }

    public Task TrackJoinClickAsync(long userId, long eventId, string source, CancellationToken ct = default) =>
        tracker.TrackAsync(userId, MetricEventType.JoinClicked, eventId, source, ct);

    public Task<MetricsSummary> GetSummaryAsync(MetricsPeriod period, CancellationToken ct = default) =>
        reader.GetSummaryAsync(period, ct);
}
