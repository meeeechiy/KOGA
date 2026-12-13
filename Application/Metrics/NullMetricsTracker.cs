namespace Application.Metrics;

public sealed class NullMetricsTracker : IMetricsTracker
{
    public static readonly NullMetricsTracker Instance = new();

    private NullMetricsTracker()
    {
    }

    public Task TrackAsync(
        long userId,
        MetricEventType eventType,
        long? entityId = null,
        string? source = null,
        CancellationToken ct = default) => Task.CompletedTask;
}
