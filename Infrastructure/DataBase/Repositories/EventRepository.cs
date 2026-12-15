using Application.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class EventRepository : IEventRepository
{
    private readonly IDbContextFactory<KogaDbContext> _dbFactory;

    public EventRepository(IDbContextFactory<KogaDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<Event?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events.FindAsync([id], ct);
    }

    public async Task<IReadOnlyList<Event>> GetByOwnerAsync(long ownerId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events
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
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events
            .Where(e => e.OwnerId != viewerId)
            .Where(e => selectedCategories.Contains(e.Category))
            .Where(e => !db.Skips.Any(s => s.UserId == viewerId && s.EventId == e.Id))
            .Where(e => !db.Favorites.Any(f => f.UserId == viewerId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .Select(e => e.Id)
            .ToListAsync(ct);
    }

    public async Task<long> AddAsync(Event ev, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Events.Add(ev);
        await db.SaveChangesAsync(ct);
        return ev.Id;
    }

    public async Task UpdateAsync(Event ev, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Events.Update(ev);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Events
            .Where(e => e.Id == id)
            .ExecuteDeleteAsync(ct);
    }

    public async Task<IReadOnlyList<Event>> GetUnseenAsync(long userId, int limit, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events
            .Where(e => !db.Skips.Any(s => s.UserId == userId && s.EventId == e.Id))
            .Where(e => e.OwnerId != userId)
            .Where(e => !db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .AsNoTracking()
            .Take(limit)
            .ToListAsync(ct);
    }
}