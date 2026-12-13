using System.Collections.Concurrent;
using Application.Sessions;
using Npgsql;

namespace Infrastructure;

public sealed class PostgresDatabaseInitializer : IDatabaseInitializer
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private volatile bool _initialized;

    public PostgresDatabaseInitializer(NpgsqlDataSource dataSource) => _dataSource = dataSource;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_initialized) return;

        await _initLock.WaitAsync(ct);
        try
        {
            if (_initialized) return;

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
                                                                grp         TEXT NOT NULL,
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

                                                            CREATE TABLE IF NOT EXISTS analytics_events (
                                                                id         BIGSERIAL PRIMARY KEY,
                                                                user_id    BIGINT NOT NULL,
                                                                event_type TEXT NOT NULL,
                                                                entity_id  BIGINT,
                                                                source     TEXT,
                                                                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
                                                            );

                                                            CREATE INDEX IF NOT EXISTS idx_events_owner ON events(owner_id);
                                                            CREATE INDEX IF NOT EXISTS idx_events_cat_id ON events(category, id DESC);
                                                            CREATE INDEX IF NOT EXISTS idx_favorites_user_created ON favorites(user_id, created_at DESC);
                                                            CREATE INDEX IF NOT EXISTS idx_analytics_type_created ON analytics_events(event_type, created_at);
                                                            CREATE INDEX IF NOT EXISTS idx_analytics_user_created ON analytics_events(user_id, created_at);
                                                            """);

            await cmd.ExecuteNonQueryAsync(ct);
            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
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