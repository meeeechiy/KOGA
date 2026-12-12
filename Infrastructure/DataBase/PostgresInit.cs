using System.Collections.Concurrent;
using System.Globalization;
using Application;
using Application.Repositories;
using Application.Users;
using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;
using Npgsql;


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
public sealed class InMemoryStateStore : IStateStore
{
    private readonly ConcurrentDictionary<long, UserSession> _map = new();
    public UserSession GetOrCreate(long userId) => _map.GetOrAdd(userId, _ => new UserSession());

    public void ClearAll(long userId)
    {
        if (_map.TryGetValue(userId, out var s)) s.ClearAll();
    }
}