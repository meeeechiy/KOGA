using Domain.Entities;

namespace Application.Repositories;

public interface IInteractionRepository
{
    Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default);
    Task<Event?> GetFavoriteAsync(long userId, long eventId, CancellationToken ct = default);
    Task MarkFavoriteAsync(long userId, long eventId, CancellationToken ct = default);
    Task MarkSkipAsync(long userId, long eventId, CancellationToken ct = default);
    Task RemoveFavoriteAndSkipAsync(long userId, long eventId, CancellationToken ct = default);
    Task RemoveSkipAsync(long userId, long eventId, CancellationToken ct = default);
}