using Domain.Entities;
using Domain.ValueObjects;

namespace Application.Repositories;

public record FeedFilter(IReadOnlyCollection<Category> Categories);

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<Event>> GetByOwnerAsync(long ownerId, CancellationToken ct = default);
    Task<IReadOnlyList<long>> GetFeedIdsAsync(long viewerId, FeedFilter filter, CancellationToken ct = default);
    Task<long> AddAsync(Event ev, CancellationToken ct = default);
    Task UpdateAsync(Event ev, CancellationToken ct = default);
    Task DeleteAsync(long id, CancellationToken ct = default);
    Task<IReadOnlyList<Event>> GetUnseenAsync(long userId, int limit, CancellationToken ct = default);
}