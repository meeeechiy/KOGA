using Application.Repositories;
using Domain.Entities;
using Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class InteractionRepository :  IInteractionRepository
{
    private readonly IDbContextFactory<KogaDbContext> _dbFactory;

    public InteractionRepository(IDbContextFactory<KogaDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }
    public async Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events
            .Where(e => db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .OrderByDescending(e => e.Id)
            .AsNoTracking()
            .ToListAsync(ct);
    }

    public async Task<Event?> GetFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Events
            .Where(e => e.Id == eventId && db.Favorites.Any(f => f.UserId == userId && f.EventId == e.Id))
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);
    }

    public async Task MarkFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var exists = await db.Favorites.AnyAsync(f => f.UserId == userId && f.EventId == eventId, ct);
        if (exists)
        {
            return; 
        }
        db.Favorites.Add(new Favorite(userId, eventId));
        await db.SaveChangesAsync(ct);
    }

    public async Task MarkSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var exists = await db.Skips.AnyAsync(s => s.UserId == userId && s.EventId == eventId, ct);
        if (!exists)
        {
            db.Skips.Add(new Skip(userId, eventId));
        }
        var favorite = await db.Favorites.FindAsync([userId, eventId], ct);
        if (favorite is not null)
        {
            db.Favorites.Remove(favorite);
        }
        await db.SaveChangesAsync(ct);
    }

    public Task RemoveFavoriteAndSkipAsync(long userId, long eventId, CancellationToken ct = default) =>
        MarkSkipAsync(userId, eventId, ct);

    public async Task RemoveSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        await db.Skips
            .Where(s => s.UserId == userId && s.EventId == eventId)
            .ExecuteDeleteAsync(ct);
    }
}