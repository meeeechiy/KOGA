namespace Application.Metrics;

public sealed record MetricsSummary(
    MetricsPeriod Period,
    int ActiveUsers,
    int ReturningUsers,
    int EventsCreated,
    int CardsViewed,
    int CardsLiked,
    int CardsDisliked,
    int TotalJoinClicks,
    int UniqueJoinPairs,
    int UniqueJoinUsers)
{
    public double AvgCardsPerActiveUser =>
        ActiveUsers > 0 ? (double)CardsViewed / ActiveUsers : 0;

    public double ReturningUsersPercent =>
        ActiveUsers > 0 ? 100.0 * ReturningUsers / ActiveUsers : 0;
}
