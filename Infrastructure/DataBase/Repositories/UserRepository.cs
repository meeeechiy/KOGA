using Application.Repositories;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class UserRepository : IUserRepository
{
    private readonly KogaDbContext _db;

    public UserRepository(KogaDbContext db)
    {
        _db = db;
    }

    public async Task UpsertAsync(long userId, long chatId, CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync([userId], ct);
        if (user is null)
        {
            var result = BotUser.Create(userId, chatId, true);
            if (result.IsFailure)
            {
                throw new InvalidOperationException(result.Error!.Message);
            }

            _db.Users.Add(result.Value);
        }
        else
        {
            var changeResult = user.ChangeChatId(chatId);
            if (changeResult.IsFailure)
            {
                throw new InvalidOperationException(changeResult.Error!.Message);
            }
        }

        await _db.SaveChangesAsync(ct);
    }

    public async Task SetNotificationsAsync(long userId, bool enabled, CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync([userId], ct);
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

        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<BotUser>> GetDueForNotificationAsync(DateOnly moscowToday,
        CancellationToken ct = default)
    {
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.NotifyEnabled)
            .Where(u => u.LastNotifiedDate == null || u.LastNotifiedDate < moscowToday)
            .ToListAsync(ct);
    }

    public async Task MarkNotifiedAsync(long userId, DateOnly moscowToday, CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync([userId], ct);
        if (user is null)
        {
            return;
        }

        user.MarkNotified(moscowToday);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> IsNotificationsEnabledAsync(long userId, CancellationToken ct = default)
    {
        var user = await _db.Users.FindAsync([userId], ct);
        return user?.NotifyEnabled ?? true;
    }
}