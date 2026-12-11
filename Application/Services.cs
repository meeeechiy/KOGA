using Application.Repositories;
using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application;

public class EventService(IEventRepository events)
{
    public Task<IReadOnlyList<Event>> GetMyEventsAsync(long userId, CancellationToken ct = default) =>
        events.GetByOwnerAsync(userId, ct);

    public async Task<Result<Event>> GetOwnedAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var ev = await events.GetByIdAsync(eventId, ct);
        if (ev is null) return Result<Event>.Fail(Error.NotFound("Event", "Мероприятие не найдено."));
        if (!ev.IsOwnedBy(userId)) return Result<Event>.Fail(EventErrors.NotOwner);
        return Result<Event>.Ok(ev);
    }

    public async Task DeleteOwnedAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var owned = await GetOwnedAsync(userId, eventId, ct);
        if (owned.IsSuccess)
            await events.DeleteAsync(eventId, ct);
    }
}

public record FeedState(bool Expired, bool Empty, Event? Event, bool CanUndo = false);

public class DiscoveryService(IEventRepository events, IInteractionRepository interactions, IStateStore states)
{
    public IReadOnlyList<string> ToggleCategory(long userId, int categoryIdx)
    {
        var session = states.GetOrCreate(userId);
        var cat = Category.FromIndex(categoryIdx);
        if (cat.IsFailure) return session.ChosenCategories;

        session.ToggleCategory(cat.Value.Name);

        return session.ChosenCategories;
    }

    public async Task<Result<FeedState>> StartFeedAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        if (session.ChosenCategories.Count == 0)
            return Result<FeedState>.Fail(Error.Validation("Feed.Empty", "Выбери хотя бы одну категорию"));

        var ids = await events.GetFeedIdsAsync(userId, session.ChosenCategories, ct);
        session.StartFeed(ids);
        return Result<FeedState>.Ok(await ResolveCardAsync(session, ct));
    }

    public Task<FeedState> CurrentAsync(long userId, CancellationToken ct = default) =>
        ResolveCardAsync(states.GetOrCreate(userId), ct);

    public async Task<FeedState> VoteAsync(long userId, bool like, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        var currentId = session.CurrentFeedId();
        if (currentId.HasValue)
        {
            var id = currentId.Value;
            if (like)
            {
                await interactions.MarkFavoriteAsync(userId, id, ct);
                session.RecordLike();
            }
            else
            {
                await interactions.MarkSkipAsync(userId, id, ct);
                session.RecordDislike(id);
            }

            session.Advance();
        }

        return await ResolveCardAsync(session, ct);
    }

    public Task<FeedState> NextAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        session.Advance();
        return ResolveCardAsync(session, ct);
    }

    public async Task<Event?> GetCurrentForJoinAsync(long userId, CancellationToken ct = default)
    {
        var currentId = states.GetOrCreate(userId).CurrentFeedId();
        return currentId.HasValue ? await events.GetByIdAsync(currentId.Value, ct) : null;
    }

    public Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default) =>
        interactions.GetFavoritesAsync(userId, ct);
    
    public Task UnfavoriteAsync(long userId, long eventId, CancellationToken ct = default) =>
        interactions.MarkSkipAsync(userId, eventId, ct);

    public Task<Event?> GetEventAsync(long eventId, CancellationToken ct = default) =>
        events.GetByIdAsync(eventId, ct);

    private async Task<FeedState> ResolveCardAsync(UserSession s, CancellationToken ct)
    {
        if (s.IsFeedExpired) return new FeedState(Expired: true, Empty: false, null);
        var currentId = s.CurrentFeedId();
        while (currentId.HasValue)
        {
            var ev = await events.GetByIdAsync(currentId.Value, ct);
            if (ev is not null) return new FeedState(Expired: false, Empty: false, ev, CanUndo: s.CanUndo);
            s.Advance();
            currentId = s.CurrentFeedId();
        }

        return new FeedState(Expired: false, Empty: true, null, CanUndo: s.CanUndo);
    }

    public async Task<FeedState> UndoDislikeAsync(long userId, CancellationToken ct = default)
    {
        var session = states.GetOrCreate(userId);
        if (!session.TryUndoDislike(out var id))
            return await ResolveCardAsync(session, ct);
        
        await interactions.RemoveSkipAsync(userId, id, ct);
        return await ResolveCardAsync(session, ct);
    }
}