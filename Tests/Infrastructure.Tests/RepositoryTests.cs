using Application.Repositories;
using Domain.Entities;
using Domain.ValueObjects;
using Infrastructure.Repositories;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tests;

[TestFixture]
public sealed class RepositoryTests
{
    private static Event MakeEvent(
        long ownerId = 10,
        string title = "Встреча",
        string category = "Спорт",
        string groupLink = "https://t.me/test_group")
    {
        return Event.Create(
            ownerId,
            EventTitle.Create(title).Value,
            EventDescription.Create("Тестовое мероприятие").Value,
            Category.FromName(category).Value,
            PeopleCount.Create("5").Value,
            null,
            GroupLink.Create(groupLink).Value,
            null).Value;
    }

    private static async Task<TestDatabase> OpenDatabaseAsync()
    {
        var database = new TestDatabase();
        await database.InitializeAsync();
        return database;
    }

    [Test]
    public async Task Add_ThenGetById_RestoresEventWithLink()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test);

        var id = await repo.AddAsync(MakeEvent());
        test.Db.ChangeTracker.Clear();

        var actual = await repo.GetByIdAsync(id);
        Assert.That(actual, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(actual!.Title.Value, Is.EqualTo("Встреча"));
            Assert.That(actual.Category.Name, Is.EqualTo("Спорт"));
            Assert.That(actual.PeopleCount.Value, Is.EqualTo(5));
            Assert.That(actual.GroupLink.Value, Is.EqualTo("https://t.me/test_group"));
        }
    }

    [Test]
    public async Task GetByOwner_ReturnsOnlyOwnEvents()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test);
        await repo.AddAsync(MakeEvent(ownerId: 10));
        await repo.AddAsync(MakeEvent(ownerId: 20));

        var events = await repo.GetByOwnerAsync(10);

        Assert.That(events, Has.Count.EqualTo(1));
        Assert.That(events[0].OwnerId, Is.EqualTo(10));
    }

    [Test]
    public async Task Update_PersistsChangedTitle()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test);
        var id = await repo.AddAsync(MakeEvent());
        var ev = (await repo.GetByIdAsync(id))!;
        ev.ChangeTitle(EventTitle.Create("Новое название").Value);

        await repo.UpdateAsync(ev);
        test.Db.ChangeTracker.Clear();

        Assert.That((await repo.GetByIdAsync(id))!.Title.Value, Is.EqualTo("Новое название"));
    }

    [Test]
    public async Task Delete_RemovesEvent()
    {
        await using var test = await OpenDatabaseAsync();
        var repo = new EventRepository(test);
        var id = await repo.AddAsync(MakeEvent());

        await repo.DeleteAsync(id);
        test.Db.ChangeTracker.Clear();

        Assert.That(await repo.GetByIdAsync(id), Is.Null);
    }

    [Test]
    public async Task Feed_FiltersOwnerCategorySkippedAndFavoritedEvents()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test);
        var interactions = new InteractionRepository(test);
        var visible = await events.AddAsync(MakeEvent(10, "Подходит", "Спорт"));
        var skipped = await events.AddAsync(MakeEvent(11, "Пропущено", "Спорт"));
        var favorited = await events.AddAsync(MakeEvent(13, "В избранном", "Спорт"));
        await events.AddAsync(MakeEvent(99, "Моё", "Спорт"));
        await events.AddAsync(MakeEvent(12, "Другая категория", "Музыка"));
        await interactions.MarkSkipAsync(99, skipped);
        await interactions.MarkFavoriteAsync(99, favorited);

        var filter = new FeedFilter([Category.FromName("Спорт").Value]);
        var ids = await events.GetFeedIdsAsync(99, filter);

        Assert.That(ids, Is.EqualTo(new[] { visible }));
    }

    [Test]
    public async Task Favorite_IsIdempotentAndCanBeRead()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test);
        var interactions = new InteractionRepository(test);
        var id = await events.AddAsync(MakeEvent());

        await interactions.MarkFavoriteAsync(42, id);
        await interactions.MarkFavoriteAsync(42, id);

        var favs = await interactions.GetFavoritesAsync(42);
        var single = await interactions.GetFavoriteAsync(42, id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(favs, Has.Count.EqualTo(1));
            Assert.That(single, Is.Not.Null);
            Assert.That(single!.Id, Is.EqualTo(id));
            Assert.That(await test.Db.Favorites.CountAsync(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task RemoveFavoriteAndSkip_RemovesFavoriteAndRemoveSkipRestoresVisibility()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test);
        var interactions = new InteractionRepository(test);
        var id = await events.AddAsync(MakeEvent());
        await interactions.MarkFavoriteAsync(42, id);

        await interactions.RemoveFavoriteAndSkipAsync(42, id);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await interactions.GetFavoritesAsync(42), Is.Empty);
            Assert.That(await interactions.GetFavoriteAsync(42, id), Is.Null);
            Assert.That(await events.GetUnseenAsync(42, 10), Is.Empty);
        }

        await interactions.RemoveSkipAsync(42, id);
        Assert.That(await events.GetUnseenAsync(42, 10), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task DeletingEvent_CascadesToFavoritesAndSkips()
    {
        await using var test = await OpenDatabaseAsync();
        var events = new EventRepository(test);
        var interactions = new InteractionRepository(test);
        var id = await events.AddAsync(MakeEvent());
        await interactions.MarkFavoriteAsync(42, id);
        await interactions.MarkSkipAsync(43, id);

        await events.DeleteAsync(id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await test.Db.Favorites.ToListAsync(), Is.Empty);
            Assert.That(await test.Db.Skips.ToListAsync(), Is.Empty);
        }
    }

    [Test]
    public async Task User_UpsertAndNotifications_Persist()
    {
        await using var test = await OpenDatabaseAsync();
        var users = new UserRepository(test);
        var today = new DateOnly(2026, 12, 13);

        await users.UpsertAsync(123, 456);
        await users.UpsertAsync(123, 789);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await test.Db.Users.CountAsync(), Is.EqualTo(1));
            Assert.That((await test.Db.Users.SingleAsync()).ChatId, Is.EqualTo(789));
        }

        await users.SetNotificationsAsync(123, false);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await users.IsNotificationsEnabledAsync(123), Is.False);
            Assert.That(await users.GetDueForNotificationAsync(today), Is.Empty);
        }

        await users.SetNotificationsAsync(123, true);
        Assert.That(await users.GetDueForNotificationAsync(today), Has.Count.EqualTo(1));

        await users.MarkNotifiedAsync(123, today);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(await users.GetDueForNotificationAsync(today), Is.Empty);
            Assert.That(await users.GetDueForNotificationAsync(today.AddDays(1)), Has.Count.EqualTo(1));
        }
    }
}

internal sealed class TestDatabase : IDbContextFactory<KogaDbContext>, IAsyncDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private DbContextOptions<KogaDbContext> _options = null!;
    public KogaDbContext Db { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _connection.OpenAsync();
        _options = new DbContextOptionsBuilder<KogaDbContext>()
            .UseSqlite(_connection)
            .Options;
        Db = new KogaDbContext(_options);
        await Db.Database.EnsureCreatedAsync();
    }

    public KogaDbContext CreateDbContext() => new(_options);

    public async ValueTask DisposeAsync()
    {
        if (Db is not null)
            await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
