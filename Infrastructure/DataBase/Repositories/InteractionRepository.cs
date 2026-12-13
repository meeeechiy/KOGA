using Application.Repositories;
using Domain.Entities;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class InteractionRepository :  IInteractionRepository
{
    private readonly KogaDbContext _db;

    public InteractionRepository(KogaDbContext db)
    {
        _db = db;
    }
    public async Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default)
    {
        return await _db.Events
            .Where(e => _db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<Event?> GetFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        return await _db.Events
            .Where(e => e.Id == eventId && _db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task MarkFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var exists = await _db.Favorites.AnyAsync(f => f.UserId == userId && f.EventId == eventId, ct);
        if (exists)
        {
            return; 
        }
        _db.Favorites.Add(new Favorite(userId, eventId));
        await _db.SaveChangesAsync(ct);
    }

    public async Task MarkSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        var exists = await _db.Skips.AnyAsync(s => s.UserId == userId && s.EventId == eventId, ct);
        if (!exists)
        {
            _db.Skips.Add(new Skip(userId, eventId));
        }
        var favorite = await _db.Favorites.FindAsync([userId, eventId], ct);
        if (favorite is not null)
        {
            _db.Favorites.Remove(favorite);
        }
        await _db.SaveChangesAsync(ct);
    }

    public Task RemoveFavoriteAndSkipAsync(long userId, long eventId, CancellationToken ct = default) =>
        MarkSkipAsync(userId, eventId, ct);

    public async Task RemoveSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await _db.Skips
            .Where(s => s.UserId == userId && s.EventId == eventId)
            .ExecuteDeleteAsync(ct);
    }
}