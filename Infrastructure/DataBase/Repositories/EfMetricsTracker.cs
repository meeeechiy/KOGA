using Application.Metrics;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Repositories;

public sealed class EfMetricsTracker(
    KogaDbContext db,
    TimeProvider timeProvider,
    ILogger<EfMetricsTracker> logger) : IMetricsTracker
{
    public async Task TrackAsync(
        long userId,
        MetricEventType eventType,
        long? entityId = null,
        string? source = null,
        CancellationToken ct = default)
    {
        var entry = new AnalyticsEvent(
            userId,
            eventType,
            entityId,
            source,
            timeProvider.GetUtcNow().UtcDateTime);

        try
        {
            db.AnalyticsEvents.Add(entry);
            await db.SaveChangesAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            db.Entry(entry).State = EntityState.Detached;
            throw;
        }
        catch (Exception ex)
        {
            db.Entry(entry).State = EntityState.Detached;
            logger.LogWarning(ex, "Не удалось записать метрику {EventType} для пользователя {UserId}", eventType, userId);
        }
    }
}
