using Application.Repositories;
using Domain.Entities;
using Domain.Errors;
using Domain.helpers;

namespace Application.Services;

public sealed class EventService(IEventRepository events)
{
    public Task<IReadOnlyList<Event>> GetMyEventsAsync(long userId, CancellationToken ct = default) =>
        events.GetByOwnerAsync(userId, ct);

    public async Task<Result<Event>> GetOwnedAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var ev = await events.GetByIdAsync(eventId, ct);
        if (ev is null) return Result<Event>.Fail(EventErrors.NotFound);
        if (!ev.IsOwnedBy(userId)) return Result<Event>.Fail(EventErrors.NotOwner);
        return Result<Event>.Ok(ev);
    }

    public async Task<Result> DeleteOwnedAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var owned = await GetOwnedAsync(userId, eventId, ct);
        if (owned.IsFailure)
            return Result.Fail(owned.Error!);

        await events.DeleteAsync(eventId, ct);
        return Result.Ok();
    }
}