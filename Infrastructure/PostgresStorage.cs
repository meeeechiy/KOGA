using System.Collections.Concurrent;
using System.Globalization;
using Application;
using Application.Repositories;
using Application.Users;
using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;
using Npgsql;
using Application.Sessions;

namespace Infrastructure;

public sealed class PostgresDatabaseInitializer : IDatabaseInitializer
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresDatabaseInitializer(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        CREATE TABLE IF NOT EXISTS events (
                                                            id          BIGSERIAL PRIMARY KEY,
                                                            owner_id    BIGINT NOT NULL,
                                                            title       TEXT NOT NULL,
                                                            category    TEXT NOT NULL,
                                                            event_date  DATE,
                                                            description TEXT NOT NULL,
                                                            people      INTEGER NOT NULL,
                                                            photo       TEXT,
                                                            emoji       TEXT NOT NULL DEFAULT '🎉',
                                                            grp         TEXT,
                                                            created_at  TIMESTAMPTZ NOT NULL DEFAULT NOW()
                                                        );

                                                        CREATE TABLE IF NOT EXISTS favorites (
                                                            user_id    BIGINT NOT NULL,
                                                            event_id   BIGINT NOT NULL REFERENCES events(id) ON DELETE CASCADE,
                                                            created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                                            PRIMARY KEY (user_id, event_id)
                                                        );

                                                        CREATE TABLE IF NOT EXISTS skips (
                                                            user_id    BIGINT NOT NULL,
                                                            event_id   BIGINT NOT NULL REFERENCES events(id) ON DELETE CASCADE,
                                                            created_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                                                            PRIMARY KEY (user_id, event_id)
                                                        );

                                                        CREATE TABLE IF NOT EXISTS users (
                                                            user_id            BIGINT PRIMARY KEY,
                                                            chat_id            BIGINT NOT NULL,
                                                            notify_enabled     BOOLEAN NOT NULL DEFAULT TRUE,
                                                            last_notified_date DATE,
                                                            created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
                                                        );

                                                        CREATE INDEX IF NOT EXISTS idx_events_owner ON events(owner_id);
                                                        CREATE INDEX IF NOT EXISTS idx_events_cat_id ON events(category, id DESC);
                                                        CREATE INDEX IF NOT EXISTS idx_favorites_user_created ON favorites(user_id, created_at DESC);
                                                        """);

        await cmd.ExecuteNonQueryAsync(ct);
    }
}

public sealed class PostgresEventRepository : IEventRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresEventRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task<Event?> GetByIdAsync(long id, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("SELECT * FROM events WHERE id = @id;");
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? Map(r) : null;
    }

    public async Task<IReadOnlyList<Event>> GetByOwnerAsync(long ownerId, CancellationToken ct = default)
    {
        await using var cmd =
            _dataSource.CreateCommand("SELECT * FROM events WHERE owner_id = @ownerId ORDER BY id DESC;");
        cmd.Parameters.AddWithValue("ownerId", ownerId);
        return await ReadAllAsync(cmd, ct);
    }

    public async Task<IReadOnlyList<long>> GetFeedIdsAsync(long viewerId, FeedFilter filter,
        CancellationToken ct = default)
    {
        if (filter.Categories.Count == 0) return [];

        await using var cmd = _dataSource.CreateCommand("""
                                                        SELECT e.id
                                                        FROM events e
                                                        WHERE e.category = ANY(@categories)
                                                          AND e.owner_id <> @v
                                                          AND NOT EXISTS (
                                                              SELECT 1 FROM skips s
                                                              WHERE s.user_id = @v AND s.event_id = e.id
                                                          )
                                                          AND NOT EXISTS (
                                                              SELECT 1 FROM favorites f
                                                              WHERE f.user_id = @v AND f.event_id = e.id
                                                          )
                                                        ORDER BY e.id DESC;
                                                        """);
        cmd.Parameters.AddWithValue("categories", filter.Categories.Select(c => c.Name).ToArray());
        cmd.Parameters.AddWithValue("v", viewerId);

        var ids = new List<long>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) ids.Add(r.GetInt64(0));
        return ids;
    }

    public async Task<IReadOnlyList<Event>> GetUnseenAsync(long userId, int limit, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        SELECT e.*
                                                        FROM events e
                                                        WHERE e.owner_id <> @u
                                                          AND NOT EXISTS (SELECT 1 FROM skips s WHERE s.user_id = @u AND s.event_id = e.id)
                                                          AND NOT EXISTS (SELECT 1 FROM favorites f WHERE f.user_id = @u AND f.event_id = e.id)
                                                        ORDER BY e.id DESC
                                                        LIMIT @limit;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("limit", limit);
        return await ReadAllAsync(cmd, ct);
    }

    public async Task<long> AddAsync(Event ev, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        INSERT INTO events (owner_id, title, category, event_date, description, people, photo, emoji, grp)
                                                        VALUES (@o, @t, @c, @d, @desc, @p, @ph, @e, @g)
                                                        RETURNING id;
                                                        """);
        cmd.Parameters.AddWithValue("o", ev.OwnerId);
        BindFields(cmd, ev);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
    }

    public async Task AddRangeAsync(IEnumerable<Event> events, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        const string sql = """
                           INSERT INTO events (owner_id, title, category, event_date, description, people, photo, emoji, grp)
                           VALUES (@o, @t, @c, @d, @desc, @p, @ph, @e, @g);
                           """;

        foreach (var ev in events)
        {
            await using var cmd = new NpgsqlCommand(sql, conn, tx);
            cmd.Parameters.AddWithValue("o", ev.OwnerId);
            BindFields(cmd, ev);
            await cmd.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task UpdateAsync(Event ev, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        UPDATE events
                                                        SET title = @t, category = @c, event_date = @d, description = @desc,
                                                            people = @p, photo = @ph, emoji = @e, grp = @g
                                                        WHERE id = @id;
                                                        """);
        cmd.Parameters.AddWithValue("id", ev.Id);
        BindFields(cmd, ev);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task DeleteAsync(long id, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("DELETE FROM events WHERE id = @id;");
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> HasDemoEventsAsync(CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("SELECT EXISTS (SELECT 1 FROM events WHERE owner_id = 0);");
        return await cmd.ExecuteScalarAsync(ct) is true;
    }

    private static void BindFields(NpgsqlCommand cmd, Event ev)
    {
        cmd.Parameters.AddWithValue("t", ev.Title.Value);
        cmd.Parameters.AddWithValue("c", ev.Category.Name);

        cmd.Parameters.AddWithValue(
            "d",
            NpgsqlTypes.NpgsqlDbType.Date,
            (object?)ev.Date?.Value ?? DBNull.Value);

        cmd.Parameters.AddWithValue("desc", ev.Description.Value);
        cmd.Parameters.AddWithValue("p", ev.PeopleCount.Value);

        cmd.Parameters.AddWithValue(
            "ph",
            NpgsqlTypes.NpgsqlDbType.Text,
            (object?)ev.PhotoFileId ?? DBNull.Value);

        cmd.Parameters.AddWithValue("e", ev.Category.Emoji);
        cmd.Parameters.AddWithValue("g", ev.GroupLink.Value);
    }

    internal static async Task<IReadOnlyList<Event>> ReadAllAsync(NpgsqlCommand cmd, CancellationToken ct)
    {
        var list = new List<Event>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct)) list.Add(Map(r));
        return list;
    }

    internal static Event Map(NpgsqlDataReader r)
    {
        var dateOrd = r.GetOrdinal("event_date");
        var photoOrd = r.GetOrdinal("photo");
        var grpOrd = r.GetOrdinal("grp");
        var id = r.GetInt64(r.GetOrdinal("id"));
        var ownerId = r.GetInt64(r.GetOrdinal("owner_id"));
        var title = RequireValue(EventTitle.Create(r.GetString(r.GetOrdinal("title"))));

        var description = RequireValue(EventDescription.Create(r.GetString(r.GetOrdinal("description"))));

        var category = RequireValue(Category.FromName(r.GetString(r.GetOrdinal("category"))));

        var people =
            RequireValue(PeopleCount.Create(r.GetInt32(r.GetOrdinal("people")).ToString(CultureInfo.InvariantCulture)));

        var date = r.IsDBNull(dateOrd) ? null : EventDate.Restore(r.GetFieldValue<DateOnly>(dateOrd));

        var photo = r.IsDBNull(photoOrd) ? null : r.GetString(photoOrd);

        var groupLink = RequireValue(GroupLink.Create(r.IsDBNull(grpOrd) ? null : r.GetString(grpOrd)));

        return RequireValue(Event.Restore(id, ownerId, title, description, category, people, date, groupLink, photo));
    }

    private static T RequireValue<T>(Result<T> result)
    {
        if (result.IsFailure)
        {
            throw new InvalidOperationException(
                $"Некорректные данные в БД: {result.Error!.Message}");
        }

        return result.Value;
    }
}

public sealed class PostgresInteractionRepository : IInteractionRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresInteractionRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task<IReadOnlyList<Event>> GetFavoritesAsync(long userId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        SELECT e.*
                                                        FROM favorites f
                                                        JOIN events e ON e.id = f.event_id
                                                        WHERE f.user_id = @u
                                                        ORDER BY f.created_at DESC, f.event_id DESC;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        return await PostgresEventRepository.ReadAllAsync(cmd, ct);
    }
    
    public async Task<Event?> GetFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        SELECT e.*
                                                        FROM favorites f
                                                        JOIN events e ON e.id = f.event_id
                                                        WHERE f.user_id = @u AND f.event_id = @e;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("e", eventId);
        await using var r = await cmd.ExecuteReaderAsync(ct);
        return await r.ReadAsync(ct) ? PostgresEventRepository.Map(r) : null;
    }

    public async Task RemoveFavoriteAndSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var conn = await _dataSource.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        await using (var c1 = new NpgsqlCommand("""
                                                INSERT INTO skips (user_id, event_id)
                                                VALUES (@u, @e)
                                                ON CONFLICT (user_id, event_id) DO NOTHING;
                                                """, conn, tx))
        {
            c1.Parameters.AddWithValue("u", userId);
            c1.Parameters.AddWithValue("e", eventId);
            await c1.ExecuteNonQueryAsync(ct);
        }

        await using (var c2 = new NpgsqlCommand(
                         "DELETE FROM favorites WHERE user_id = @u AND event_id = @e;", conn, tx))
        {
            c2.Parameters.AddWithValue("u", userId);
            c2.Parameters.AddWithValue("e", eventId);
            await c2.ExecuteNonQueryAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task MarkFavoriteAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        INSERT INTO favorites (user_id, event_id)
                                                        VALUES (@u, @e)
                                                        ON CONFLICT (user_id, event_id) DO NOTHING;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("e", eventId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task MarkSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        INSERT INTO skips (user_id, event_id)
                                                        VALUES (@u, @e)
                                                        ON CONFLICT (user_id, event_id) DO NOTHING;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("e", eventId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task RemoveSkipAsync(long userId, long eventId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand(
            "DELETE FROM skips WHERE user_id = @u AND event_id = @e;");
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("e", eventId);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}

public sealed class PostgresUserRepository : IUserRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public PostgresUserRepository(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task UpsertAsync(long userId, long chatId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        INSERT INTO users (user_id, chat_id)
                                                        VALUES (@u, @c)
                                                        ON CONFLICT (user_id) DO UPDATE SET chat_id = EXCLUDED.chat_id;
                                                        """);
        cmd.Parameters.AddWithValue("u", userId);
        cmd.Parameters.AddWithValue("c", chatId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task SetNotificationsAsync(long userId, bool enabled, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand(
            "UPDATE users SET notify_enabled = @enabled WHERE user_id = @u;");
        cmd.Parameters.AddWithValue("enabled", enabled);
        cmd.Parameters.AddWithValue("u", userId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<IReadOnlyList<BotUser>> GetDueForNotificationAsync(DateOnly moscowToday,
        CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand("""
                                                        SELECT user_id, chat_id, notify_enabled
                                                        FROM users
                                                        WHERE notify_enabled = TRUE
                                                          AND (last_notified_date IS NULL OR last_notified_date < @today);
                                                        """);
        cmd.Parameters.AddWithValue("today", moscowToday);

        var list = new List<BotUser>();
        await using var r = await cmd.ExecuteReaderAsync(ct);
        while (await r.ReadAsync(ct))
        {
            var user = BotUser.Create(r.GetInt64(0), r.GetInt64(1), r.GetBoolean(2));
            if (user.IsFailure)
            {
                throw new InvalidOperationException(user.Error!.Message);
            }

            list.Add(user.Value);
        }

        return list;
    }

    public async Task MarkNotifiedAsync(long userId, DateOnly moscowToday, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand(
            "UPDATE users SET last_notified_date = @today WHERE user_id = @u;");
        cmd.Parameters.AddWithValue("today", moscowToday);
        cmd.Parameters.AddWithValue("u", userId);
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<bool> IsNotificationsEnabledAsync(long userId, CancellationToken ct = default)
    {
        await using var cmd = _dataSource.CreateCommand(
            "SELECT notify_enabled FROM users WHERE user_id = @u;");
        cmd.Parameters.AddWithValue("u", userId);
        return await cmd.ExecuteScalarAsync(ct) is not false;
    }
}

public sealed class InMemoryStateStore : IStateStore
{
    private readonly ConcurrentDictionary<long, UserSession> _map = new();
    public UserSession GetOrCreate(long userId) => _map.GetOrAdd(userId, _ => new UserSession());

    public void ClearAll(long userId)
    {
        if (_map.TryGetValue(userId, out var s)) s.ClearAll();
    }
}