using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure;
using Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Koga.Bot.Infrastructure.Tests;

public sealed class RepositoryTests
{
    private static Event MakeEvent(long ownerId = 10, string title = "Встреча", string category = "Спорт")
    {
        return Event.Create(
            ownerId,
            EventTitle.Create(title).Value,
            EventDescription.Create("Тестовое мероприятие").Value,
            Category.FromName(category).Value,
            PeopleCount.Create("5").Value,
            null,
            null, // В актуальном Domain GroupLink необязательный.
            null).Value;
    }

    private static async Task<TestDatabase> OpenDatabaseAsync()
    {
        var database = new TestDatabase();
        await database.InitializeAsync();
        return database;
    }

    [Fact]
    public async Task Add_ThenGetById_RestoresEventWithNullLink()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test.Db);

        var id = await repo.AddAsync(MakeEvent());
        test.Db.ChangeTracker.Clear(); // Заставляем EF читать запись заново из БД.

        var actual = await repo.GetByIdAsync(id);
        Assert.NotNull(actual);
        Assert.Equal("Встреча", actual.Title.Value);
        Assert.Equal("Спорт", actual.Category.Name);
        Assert.Equal(5, actual.PeopleCount.Value);
        Assert.Null(actual.GroupLink);
    }

    [Fact]
    public async Task GetByOwner_ReturnsOnlyOwnEvents()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test.Db);
        await repo.AddAsync(MakeEvent(ownerId: 10));
        await repo.AddAsync(MakeEvent(ownerId: 20));

        var events = await repo.GetByOwnerAsync(10);

        Assert.Single(events);
        Assert.Equal(10, events[0].OwnerId);
    }

    [Fact]
    public async Task Update_PersistsChangedTitle()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test.Db);
        var id = await repo.AddAsync(MakeEvent());
        var ev = (await repo.GetByIdAsync(id))!;
        ev.ChangeTitle(EventTitle.Create("Новое название").Value);

        await repo.UpdateAsync(ev);
        test.Db.ChangeTracker.Clear();

        Assert.Equal("Новое название", (await repo.GetByIdAsync(id))!.Title.Value);
    }

    [Fact]
    public async Task Delete_RemovesEvent()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test.Db);
        var id = await repo.AddAsync(MakeEvent());

        await repo.DeleteAsync(id);
        test.Db.ChangeTracker.Clear();

        Assert.Null(await repo.GetByIdAsync(id));
    }

    [Fact]
    public async Task Feed_FiltersOwnerCategoryAndSkippedEvents()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test.Db);
        var interactions = new InteractionRepository(test.Db);
        var visible = await events.AddAsync(MakeEvent(10, "Подходит", "Спорт"));
        var skipped = await events.AddAsync(MakeEvent(11, "Пропущено", "Спорт"));
        await events.AddAsync(MakeEvent(99, "Моё", "Спорт"));
        await events.AddAsync(MakeEvent(12, "Другая категория", "Музыка"));
        await interactions.MarkSkipAsync(99, skipped);

        var ids = await events.GetFeedIdsAsync(99, ["Спорт"]);

        Assert.Equal(new[] { visible }, ids.OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task Favorite_IsIdempotentAndCanBeRead()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test.Db);
        var interactions = new InteractionRepository(test.Db);
        var id = await events.AddAsync(MakeEvent());

        await interactions.MarkFavoriteAsync(42, id);
        await interactions.MarkFavoriteAsync(42, id);

        Assert.Single(await interactions.GetFavoritesAsync(42));
        Assert.Equal(1, await test.Db.Favorites.CountAsync());
    }

    [Fact]
    public async Task Skip_RemovesFavoriteAndRemoveSkipRestoresVisibility()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test.Db);
        var interactions = new InteractionRepository(test.Db);
        var id = await events.AddAsync(MakeEvent());
        await interactions.MarkFavoriteAsync(42, id);

        await interactions.MarkSkipAsync(42, id);
        Assert.Empty(await interactions.GetFavoritesAsync(42));
        Assert.Empty(await events.GetUnseenAsync(42, 10));

        await interactions.RemoveSkipAsync(42, id);
        Assert.Single(await events.GetUnseenAsync(42, 10));
    }

    [Fact]
    public async Task DeletingEvent_CascadesToFavoritesAndSkips()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test.Db);
        var interactions = new InteractionRepository(test.Db);
        var id = await events.AddAsync(MakeEvent());
        await interactions.MarkFavoriteAsync(42, id);
        await interactions.MarkSkipAsync(43, id);

        await events.DeleteAsync(id);

        Assert.Empty(await test.Db.Favorites.ToListAsync());
        Assert.Empty(await test.Db.Skips.ToListAsync());
    }

    [Fact]
    public async Task User_UpsertAndNotifications_Persist()
    {
        await using var test = await OpenDatabaseAsync();
        var users = new UserRepository(test.Db);
        var today = new DateOnly(2026, 12, 13);
        await users.UpsertAsync(123, 456);
        await users.UpsertAsync(123, 789);
        Assert.Equal(1, await test.Db.Users.CountAsync());
        Assert.Equal(789, (await test.Db.Users.SingleAsync()).ChatId);

        await users.SetNotificationsAsync(123, false);
        Assert.False(await users.IsNotificationsEnabledAsync(123));
        Assert.Empty(await users.GetDueForNotificationAsync(today));

        await users.SetNotificationsAsync(123, true);
        Assert.Single(await users.GetDueForNotificationAsync(today));
        await users.MarkNotifiedAsync(123, today);
        Assert.Empty(await users.GetDueForNotificationAsync(today));
        Assert.Single(await users.GetDueForNotificationAsync(today.AddDays(1)));
    }
}

internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    public KogaDbContext Db { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        var options = new DbContextOptionsBuilder<KogaDbContext>()
            .UseSqlite(_connection)
            .Options;
        Db = new KogaDbContext(options);
        await Db.Database.EnsureCreatedAsync(); // Только одноразовая SQLite БД теста, НЕ серверная PostgreSQL.
    }

    public async ValueTask DisposeAsync()
    {
        if (Db is not null)
            await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
