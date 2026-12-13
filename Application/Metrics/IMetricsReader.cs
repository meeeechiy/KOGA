namespace Application.Metrics;

public interface IMetricsReader
{
    Task<MetricsSummary> GetSummaryAsync(MetricsPeriod period, CancellationToken ct = default);
}
