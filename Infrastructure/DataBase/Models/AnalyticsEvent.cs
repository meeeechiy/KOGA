using Application.Metrics;

namespace Infrastructure.Models;

public sealed class AnalyticsEvent
{
    public long Id { get; }
    public long UserId { get; private set; }
    public MetricEventType EventType { get; private set; }
    public long? EntityId { get; private set; }
    public string? Source { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private AnalyticsEvent()
    {
    }

    public AnalyticsEvent(
        long userId,
        MetricEventType eventType,
        long? entityId,
        string? source,
        DateTime createdAtUtc)
    {
        UserId = userId;
        EventType = eventType;
        EntityId = entityId;
        Source = source;
        CreatedAtUtc = DateTime.SpecifyKind(createdAtUtc, DateTimeKind.Utc);
    }
}
