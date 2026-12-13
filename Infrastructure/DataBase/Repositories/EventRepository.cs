using Application.Repositories;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class EventRepository : IEventRepository
{
    private readonly KogaDbContext _db;

    public EventRepository(KogaDbContext db)
    {
        _db = db;
    }

    public async Task<Event?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        return await _db.Events.FindAsync([id], ct);
    }

    public async Task<IReadOnlyList<Event>> GetByOwnerAsync(long ownerId, CancellationToken ct = default)
    {
        return await _db.Events
            .Where(e => e.OwnerId == ownerId)
            .OrderByDescending(e => e.Id)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<long>> GetFeedIdsAsync(long viewerId, FeedFilter filter,
        CancellationToken ct = default)
    {
        if (filter.Categories.Count == 0)
            return [];

        var selectedCategories = filter.Categories.ToList();
        return await _db.Events
            .Where(e => e.OwnerId != viewerId)
            .Where(e => selectedCategories.Contains(e.Category))
            .Where(e => !_db.Skips.Any(s => s.UserId == viewerId && s.EventId == e.Id))
            .Where(e => !_db.Favorites.Any(f => f.UserId == viewerId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(ct);
    }

    public async Task<long> AddAsync(Event ev, CancellationToken ct = default)
    {
        _db.Events.Add(ev);
        await _db.SaveChangesAsync(ct);
        return ev.Id;
    }

    public Task UpdateAsync(Event ev, CancellationToken ct = default)
    {
        var state = _db.Entry(ev).State;
        if (state == EntityState.Detached)
        {
            _db.Events.Update(ev);
        }

        return _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await _db.Events
            .Where(e => e.Id == id)
            .ExecuteDeleteAsync(ct);
    }

    public async Task<IReadOnlyList<Event>> GetUnseenAsync(long userId, int limit, CancellationToken ct = default)
    {
        return await _db.Events
            .Where(e => !_db.Skips.Any(s => s.UserId == userId && s.EventId == e.Id))
            .Where(e => e.OwnerId != userId)
            .Where(e => !_db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .AsNoTracking()
            .Take(limit)
            .ToListAsync(ct);
    }
}