using Application.Repositories;
using Domain.Entities;
using Domain.Errors;
using Domain.helpers;

namespace Application.Services;

public sealed class FavoritesService(IInteractionRepository interactions)
{
    public Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default) =>
        interactions.GetFavoritesAsync(userId, ct);

    public Task UnfavoriteAsync(long userId, long eventId, CancellationToken ct = default) =>
        interactions.RemoveFavoriteAndSkipAsync(userId, eventId, ct);

    public async Task<Result<Event>> GetFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var ev = await interactions.GetFavoriteAsync(userId, eventId, ct);
        return ev is null
            ? Result<Event>.Fail(EventErrors.NotFound)
            : Result<Event>.Ok(ev);
    }
}