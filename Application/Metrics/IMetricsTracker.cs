namespace Application.Metrics;

public interface IMetricsTracker
{
    Task TrackAsync(
        long userId,
        MetricEventType eventType,
        long? entityId = null,
        string? source = null,
        CancellationToken ct = default);
}
