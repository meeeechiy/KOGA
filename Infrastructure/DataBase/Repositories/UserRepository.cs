using Application.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly IDbContextFactory<KogaDbContext> _dbFactory;

    public UserRepository(IDbContextFactory<KogaDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task UpsertAsync(long userId, long chatId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null)
        {
            var result = BotUser.Create(userId, chatId, true);
            if (result.IsFailure)
            {
                throw new InvalidOperationException(result.Error!.Message);
            }

            db.Users.Add(result.Value);
        }
        else
        {
            var changeResult = user.ChangeChatId(chatId);
            if (changeResult.IsFailure)
            {
                throw new InvalidOperationException(changeResult.Error!.Message);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task SetNotificationsAsync(long userId, bool enabled, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null)
        {
            return;
        }

        if (enabled)
        {
            user.EnableNotifications();
        }
        else
        {
            user.DisableNotifications();
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<BotUser>> GetDueForNotificationAsync(DateOnly moscowToday,
        CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        return await db.Users
            .AsNoTracking()
            .Where(u => u.NotifyEnabled)
            .Where(u => u.LastNotifiedDate == null || u.LastNotifiedDate < moscowToday)
            .ToListAsync(ct);
    }

    public async Task MarkNotifiedAsync(long userId, DateOnly moscowToday, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FindAsync([userId], ct);
        if (user is null)
        {
            return;
        }

        user.MarkNotified(moscowToday);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsNotificationsEnabledAsync(long userId, CancellationToken ct = default)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        var user = await db.Users.FindAsync([userId], ct);
        return user?.NotifyEnabled ?? true;
    }
}