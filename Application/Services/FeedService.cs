using Application.Metrics;
using Application.Repositories;
using Application.Sessions;
using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Services;

public sealed class FeedService(
    IEventRepository events,
    IInteractionRepository interactions,
    IStateStore states,
    IMetricsTracker? metrics = null)
{
    private readonly IMetricsTracker _metrics = metrics ?? NullMetricsTracker.Instance;

    public IReadOnlySet<Category> ToggleCategory(long userId, int categoryIdx)
    {
        var session = states.GetOrCreate(userId);
        var cat = Category.FromIndex(categoryIdx);
        if (cat.IsFailure) return session.Categories.Chosen;

        session.Categories.Toggle(cat.Value);
        return session.Categories.Chosen;
    }

    public async Task<Result<FeedState>> StartFeedAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        if (session.Categories.IsEmpty)
            return Result<FeedState>.Fail(FeedErrors.EmptyCategories);

        var ids = await events.GetFeedIdsAsync(userId, new FeedFilter(session.Categories.Chosen), ct);
        session.StartFeed(ids);
        return Result<FeedState>.Ok(await ResolveCardAsync(userId, session, trackView: true, ct));
    }

    public IReadOnlySet<Category> GetChosenCategories(long userId) =>
        states.GetOrCreate(userId).Categories.Chosen;

    public Task<FeedState> CurrentAsync(long userId, CancellationToken ct = default) =>
        ResolveCardAsync(userId, states.GetOrCreate(userId), trackView: false, ct);

    public async Task<FeedState> VoteAsync(long userId, bool like, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        if (session.Feed is { CurrentId: { } id } feed)
        {
            if (like)
            {
                await interactions.MarkFavoriteAsync(userId, id, ct);
                feed.RecordLike();
                await _metrics.TrackAsync(userId, MetricEventType.CardLiked, id, ct: ct);
            }
            else
            {
                await interactions.MarkSkipAsync(userId, id, ct);
                feed.RecordDislike();
                await _metrics.TrackAsync(userId, MetricEventType.CardDisliked, id, ct: ct);
            }
        }

        return await ResolveCardAsync(userId, session, trackView: true, ct);
    }

    public Task<FeedState> NextAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        session.Feed?.MoveNext();
        return ResolveCardAsync(userId, session, trackView: true, ct);
    }

    public async Task<Event?> GetCurrentForJoinAsync(long userId, CancellationToken ct = default)
    {
        var currentId = states.GetOrCreate(userId).Feed?.CurrentId;
        return currentId is { } id ? await events.GetByIdAsync(id, ct) : null;
    }

    public async Task<FeedState> UndoDislikeAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        if (session.Feed is not { } feed || feed.PeekUndoEventId() is not { } eventId)
            return await ResolveCardAsync(userId, session, trackView: false, ct);

        await interactions.RemoveSkipAsync(userId, eventId, ct);
        feed.CommitUndo();
        return await ResolveCardAsync(userId, session, trackView: false, ct);
    }

    private async Task<FeedState> ResolveCardAsync(
        long userId,
        UserSession session,
        bool trackView,
        CancellationToken ct)
    {
        if (session.Feed is not { } feed)
            return new FeedState.Expired();

        while (feed.CurrentId is { } id)
        {
            var ev = await events.GetByIdAsync(id, ct);
            if (ev is not null)
            {
                if (trackView)
                    await _metrics.TrackAsync(userId, MetricEventType.CardViewed, ev.Id, ct: ct);

                return new FeedState.Card(ev, feed.CanUndo);
            }

            feed.SkipMissing();
        }

        return new FeedState.Empty(feed.CanUndo);
    }
}
