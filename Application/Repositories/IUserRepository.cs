using Application.Users;

namespace Application.Repositories;

public interface IUserRepository
{
    Task UpsertAsync(long userId, long chatId, CancellationToken ct = default);
    Task SetNotificationsAsync(long userId, bool enabled, CancellationToken ct = default);
    Task<IReadOnlyList<BotUser>> GetDueForNotificationAsync(DateOnly moscowToday, CancellationToken ct = default);
    Task MarkNotifiedAsync(long userId, DateOnly moscowToday, CancellationToken ct = default);
    Task<bool> IsNotificationsEnabledAsync(long userId, CancellationToken ct = default);
}