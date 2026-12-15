using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Domain.Entities;
using FakeItEasy;
using Infrastructure;
using UI.Handlers.Discovery;
using UI.Tests.TestHelpers;

namespace UI.Tests.Handlers;

[TestFixture]
public sealed class DiscoveryHandlersTests
{
    private sealed class DiscoveryEnv
    {
        public FakeStateStore States { get; } = new();
        public IEventRepository Events { get; } = A.Fake<IEventRepository>();
        public IInteractionRepository Interactions { get; } = A.Fake<IInteractionRepository>();
        public IMetricsTracker Tracker { get; } = A.Fake<IMetricsTracker>();
        public IMetricsReader Reader { get; } = A.Fake<IMetricsReader>();
        public IBotPort Bot { get; } = A.Fake<IBotPort>();
        public ScreenHelper Screen { get; }
        public FeedService Feed { get; }
        public FavoritesService Favorites { get; }
        public MetricsService Metrics { get; }
        public DiscoveryView View { get; }

        public DiscoveryEnv()
        {
            Screen = new ScreenHelper(Bot);
            Feed = new FeedService(Events, Interactions, States, Tracker);
            Favorites = new FavoritesService(Interactions);
            Metrics = new MetricsService(Tracker, Reader, States);
            View = new DiscoveryView(Favorites, Screen);
        }
    }

    [Test]
    public async Task OpenCategoriesAndToggleCategory_WorkAsExpected()
    {
        var env = new DiscoveryEnv();
        var openCats = new OpenCategoriesHandler(env.Feed, env.Bot, env.Screen);
        var toggleCat = new ToggleCategoryHandler(env.Feed, env.Bot);

        var openState = await openCats.HandleAsync(UiTestData.Callback("find", userId: 10));
        var invalidToggle = await toggleCat.HandleAsync(UiTestData.Callback("cat:bad", userId: 10));
        var toggleState = await toggleCat.HandleAsync(UiTestData.Callback("cat:0", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(openState, Is.EqualTo(BotState.CategoryPicker));
            Assert.That(invalidToggle, Is.Null);
            Assert.That(toggleState, Is.EqualTo(BotState.CategoryPicker));
            Assert.That(env.Feed.GetChosenCategories(10), Has.Count.EqualTo(1));
        }

        A.CallTo(() => env.Bot.EditMarkupAsync(100, 50, A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task StartFeedHandler_CoversEmptyCategoriesEmptyResultsAndCard()
    {
        var env = new DiscoveryEnv();
        var handler = new StartFeedHandler(env.Feed, env.View, env.Bot);

        // No categories selected -> alert and null
        var noCats = await handler.HandleAsync(UiTestData.Callback("go", userId: 10));
        Assert.That(noCats, Is.Null);
        A.CallTo(() => env.Bot.AnswerCallbackAsync("cb-1", A<string>._, true, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        // Category selected, empty feed
        env.Feed.ToggleCategory(10, 0);
        A.CallTo(() => env.Events.GetFeedIdsAsync(10, A<FeedFilter>._, A<CancellationToken>._)).Returns([]);
        var emptyState = await handler.HandleAsync(UiTestData.Callback("go", userId: 10));
        Assert.That(emptyState, Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Bot.EditTextAsync(100, 50, A<string>.That.Contains("Пока всё просмотрено"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        // Category selected, 1 card
        var ev = UiTestData.RestoreEvent(id: 1, ownerId: 20, title: "Концерт", photoFileId: null);
        var expectedText = EventFormatter.CardText(ev);
        A.CallTo(() => env.Events.GetFeedIdsAsync(10, A<FeedFilter>._, A<CancellationToken>._)).Returns([1L]);
        A.CallTo(() => env.Events.GetByIdAsync(1L, A<CancellationToken>._)).Returns(ev);

        var cardState = await handler.HandleAsync(UiTestData.Callback("go", userId: 10));
        Assert.That(cardState, Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Bot.EditTextAsync(100, 50, expectedText, A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task VoteNextAndUndoHandlers_UpdateInteractionsAndFeedState()
    {
        var env = new DiscoveryEnv();
        var ev1 = UiTestData.RestoreEvent(id: 1, ownerId: 20, title: "Первое", photoFileId: null);
        var ev2 = UiTestData.RestoreEvent(id: 2, ownerId: 20, title: "Второе", photoFileId: null);
        env.Feed.ToggleCategory(10, 0);
        A.CallTo(() => env.Events.GetFeedIdsAsync(10, A<FeedFilter>._, A<CancellationToken>._)).Returns([1L, 2L]);
        A.CallTo(() => env.Events.GetByIdAsync(1L, A<CancellationToken>._)).Returns(ev1);
        A.CallTo(() => env.Events.GetByIdAsync(2L, A<CancellationToken>._)).Returns(ev2);
        await env.Feed.StartFeedAsync(10);

        var vote = new VoteFeedHandler(env.Feed, env.View, env.Bot);
        var undo = new UndoDislikeHandler(env.Feed, env.View, env.Bot);
        var next = new NextFeedHandler(env.Feed, env.View, env.Bot);

        // Dislike ev1 -> moves to ev2
        Assert.That(await vote.HandleAsync(UiTestData.Callback("dis", userId: 10)), Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Interactions.MarkSkipAsync(10, 1L, A<CancellationToken>._)).MustHaveHappenedOnceExactly();

        // Undo -> back to ev1
        Assert.That(await undo.HandleAsync(UiTestData.Callback("undo", userId: 10)), Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Interactions.RemoveSkipAsync(10, 1L, A<CancellationToken>._)).MustHaveHappenedOnceExactly();

        // Next -> moves to ev2
        Assert.That(await next.HandleAsync(UiTestData.Callback("next", userId: 10)), Is.EqualTo(BotState.Feed));

        // Like ev2
        Assert.That(await vote.HandleAsync(UiTestData.Callback("like", userId: 10)), Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Interactions.MarkFavoriteAsync(10, 2L, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task JoinCurrentHandler_CoversExpiredAndActiveFeed()
    {
        var env = new DiscoveryEnv();
        var handler = new JoinCurrentHandler(env.Feed, env.Metrics, env.View, env.Bot);

        // Expired session
        var expiredState = await handler.HandleAsync(UiTestData.Callback("joinc", userId: 10));
        Assert.That(expiredState, Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Tracker.TrackAsync(10, MetricEventType.JoinClicked, A<long?>._, A<string?>._, A<CancellationToken>._))
            .MustNotHaveHappened();
        A.CallTo(() => env.Bot.EditTextAsync(100, 50, A<string>.That.Contains("устарела"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        // Active card
        var ev = UiTestData.RestoreEvent(id: 5, ownerId: 20, title: "Квиз");
        env.Feed.ToggleCategory(10, 0);
        A.CallTo(() => env.Events.GetFeedIdsAsync(10, A<FeedFilter>._, A<CancellationToken>._)).Returns([5L]);
        A.CallTo(() => env.Events.GetByIdAsync(5L, A<CancellationToken>._)).Returns(ev);
        await env.Feed.StartFeedAsync(10);

        var activeState = await handler.HandleAsync(UiTestData.Callback("joinc", userId: 10));

        Assert.That(activeState, Is.EqualTo(BotState.Feed));
        A.CallTo(() => env.Tracker.TrackAsync(10, MetricEventType.JoinClicked, 5L, "feed", A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => env.Bot.EditTextAsync(100, 50, EventFormatter.JoinText(ev),
                A<BotKeyboard>.That.Matches(kb => UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "next")),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task FavoritesHandlers_CoverOpenListOpenEventJoinAndRemove()
    {
        var env = new DiscoveryEnv();
        var ev = UiTestData.RestoreEvent(id: 9, ownerId: 20, title: "Настолки", photoFileId: null);
        A.CallTo(() => env.Interactions.GetFavoritesAsync(10, A<CancellationToken>._)).Returns([ev]);
        A.CallTo(() => env.Interactions.GetFavoriteAsync(10, 9L, A<CancellationToken>._)).Returns(ev);
        A.CallTo(() => env.Interactions.GetFavoriteAsync(10, 404L, A<CancellationToken>._)).Returns((Event?)null);

        var openFavs = new OpenFavoritesHandler(env.View, env.Bot);
        var openFav = new OpenFavoriteEventHandler(env.Favorites, env.View, env.Bot, env.Screen);
        var joinFav = new JoinFromFavHandler(env.Favorites, env.Metrics, env.View, env.Bot);
        var removeFav = new RemoveFavoriteHandler(env.Favorites, env.View, env.Bot);

        Assert.That(await openFavs.HandleAsync(UiTestData.Callback("favs", userId: 10)), Is.EqualTo(BotState.Favorites));

        Assert.That(await openFav.HandleAsync(UiTestData.Callback("fav:bad", userId: 10)), Is.Null);
        Assert.That(await openFav.HandleAsync(UiTestData.Callback("fav:404", userId: 10)), Is.EqualTo(BotState.Favorites));
        Assert.That(await openFav.HandleAsync(UiTestData.Callback("fav:9", userId: 10)), Is.EqualTo(BotState.Favorites));

        Assert.That(await joinFav.HandleAsync(UiTestData.Callback("join:bad", userId: 10)), Is.Null);
        Assert.That(await joinFav.HandleAsync(UiTestData.Callback("join:404", userId: 10)), Is.EqualTo(BotState.Favorites));
        Assert.That(await joinFav.HandleAsync(UiTestData.Callback("join:9", userId: 10)), Is.EqualTo(BotState.Favorites));
        A.CallTo(() => env.Tracker.TrackAsync(10, MetricEventType.JoinClicked, 9L, "favorites", A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();

        Assert.That(await removeFav.HandleAsync(UiTestData.Callback("unfav:bad", userId: 10)), Is.Null);
        Assert.That(await removeFav.HandleAsync(UiTestData.Callback("unfav:9", userId: 10)), Is.EqualTo(BotState.Favorites));
        A.CallTo(() => env.Interactions.RemoveFavoriteAndSkipAsync(10, 9L, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
