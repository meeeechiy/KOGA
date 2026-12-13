using Application.Repositories;
using Application.Services;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.ValueObjects;
using FakeItEasy;

namespace Application.Tests.Services;

[TestFixture]
public sealed class FeedServiceTests
{
    private const long UserId = 100L;

    private IEventRepository _events = null!;
    private IInteractionRepository _interactions = null!;
    private FakeStateStore _states = null!;
    private FeedService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _events = A.Fake<IEventRepository>();
        _interactions = A.Fake<IInteractionRepository>();
        _states = new FakeStateStore();
        _sut = new FeedService(_events, _interactions, _states);
    }

    [Test]
    public void GetChosenCategories_InitiallyEmpty()
    {
        Assert.That(_sut.GetChosenCategories(UserId), Is.Empty);
    }

    [Test]
    public void ToggleCategory_ValidIndex_TogglesOnAndOff()
    {
        var expected = Category.FromIndex(1).Value;

        var afterEnable = _sut.ToggleCategory(UserId, 1);
        Assert.That(afterEnable, Is.EquivalentTo(new[] { expected }));

        var afterDisable = _sut.ToggleCategory(UserId, 1);
        Assert.That(afterDisable, Is.Empty);
    }

    [TestCase(-1)]
    [TestCase(8)]
    [TestCase(999)]
    public void ToggleCategory_InvalidIndex_LeavesChosenCategoriesUnchanged(int invalidIdx)
    {
        var existing = Category.FromIndex(0).Value;
        _sut.ToggleCategory(UserId, 0);

        var result = _sut.ToggleCategory(UserId, invalidIdx);

        Assert.That(result, Is.EquivalentTo(new[] { existing }));
    }

    [Test]
    public void ToggleCategory_IsolatesStateBetweenUsers()
    {
        _sut.ToggleCategory(1L, 0);
        _sut.ToggleCategory(2L, 3);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_sut.GetChosenCategories(1L), Is.EquivalentTo(new[] { EventTestData.CategoryAt(0) }));
            Assert.That(_sut.GetChosenCategories(2L), Is.EquivalentTo(new[] { EventTestData.CategoryAt(3) }));
        }
    }

    [Test]
    public async Task StartFeedAsync_WhenNoCategoriesChosen_ReturnsEmptyCategoriesFailureWithoutQueryingRepository()
    {
        var result = await _sut.StartFeedAsync(UserId);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(FeedErrors.EmptyCategories));
        A.CallTo(() => _events.GetFeedIdsAsync(A<long>.Ignored, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task StartFeedAsync_QueriesWithChosenCategoriesAndReturnsFirstCard()
    {
        var cat0 = EventTestData.CategoryAt(0);
        var cat2 = EventTestData.CategoryAt(2);
        var ev1 = EventTestData.RestoreEvent(id: 11L, ownerId: 500L);

        _sut.ToggleCategory(UserId, 0);
        _sut.ToggleCategory(UserId, 2);

        A.CallTo(() => _events.GetFeedIdsAsync(
                UserId,
                A<FeedFilter>.That.Matches(f =>
                    f.Categories.Count == 2 &&
                    f.Categories.Contains(cat0) &&
                    f.Categories.Contains(cat2)),
                A<CancellationToken>.Ignored))
            .Returns([11L, 12L]);
        A.CallTo(() => _events.GetByIdAsync(11L, A<CancellationToken>.Ignored)).Returns(ev1);

        var result = await _sut.StartFeedAsync(UserId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new FeedState.Card(ev1, CanUndo: false)));
    }

    [Test]
    public async Task StartFeedAsync_WhenRepositoryReturnsNoIds_ReturnsEmptyWithCanUndoFalse()
    {
        _sut.ToggleCategory(UserId, 0);
        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns([]);

        var result = await _sut.StartFeedAsync(UserId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new FeedState.Empty(CanUndo: false)));
    }

    [Test]
    public async Task StartFeedAsync_SkipsMissingEventsUntilFirstExistingCard()
    {
        var ev3 = EventTestData.RestoreEvent(id: 3L, ownerId: 500L);
        _sut.ToggleCategory(UserId, 0);
        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns([1L, 2L, 3L]);
        A.CallTo(() => _events.GetByIdAsync(1L, A<CancellationToken>.Ignored)).Returns((Event?)null);
        A.CallTo(() => _events.GetByIdAsync(2L, A<CancellationToken>.Ignored)).Returns((Event?)null);
        A.CallTo(() => _events.GetByIdAsync(3L, A<CancellationToken>.Ignored)).Returns(ev3);

        var result = await _sut.StartFeedAsync(UserId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new FeedState.Card(ev3, CanUndo: false)));
    }

    [Test]
    public async Task StartFeedAsync_WhenAllReturnedIdsAreMissing_ReturnsEmpty()
    {
        _sut.ToggleCategory(UserId, 0);
        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns([1L, 2L]);
        A.CallTo(() => _events.GetByIdAsync(A<long>.Ignored, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var result = await _sut.StartFeedAsync(UserId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.EqualTo(new FeedState.Empty(CanUndo: false)));
    }

    [Test]
    public async Task StartFeedAsync_RestartingFeed_ReplacesPreviousCursorAndResetsUndo()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        var ev9 = EventTestData.RestoreEvent(id: 9L, ownerId: 500L);
        _sut.ToggleCategory(UserId, 0);

        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .ReturnsNextFromSequence([1L, 2L], [9L]);
        A.CallTo(() => _events.GetByIdAsync(1L, A<CancellationToken>.Ignored)).Returns(ev1);
        A.CallTo(() => _events.GetByIdAsync(2L, A<CancellationToken>.Ignored)).Returns(ev2);
        A.CallTo(() => _events.GetByIdAsync(9L, A<CancellationToken>.Ignored)).Returns(ev9);

        await _sut.StartFeedAsync(UserId);
        await _sut.VoteAsync(UserId, like: false);

        var restarted = await _sut.StartFeedAsync(UserId);

        Assert.That(restarted.IsSuccess, Is.True);
        Assert.That(restarted.Value, Is.EqualTo(new FeedState.Card(ev9, CanUndo: false)));
    }

    [Test]
    public async Task CurrentAsync_WhenFeedNotStarted_ReturnsExpired()
    {
        var state = await _sut.CurrentAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Expired()));
    }

    [Test]
    public async Task CurrentAsync_WhenCurrentEventWasDeleted_SkipsToNextAvailableCard()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);

        A.CallTo(() => _events.GetByIdAsync(1L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var state = await _sut.CurrentAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev2, CanUndo: false)));
    }

    [Test]
    public async Task VoteAsync_WhenFeedNotStarted_ReturnsExpiredWithoutRecordingInteraction()
    {
        var state = await _sut.VoteAsync(UserId, like: true);

        Assert.That(state, Is.EqualTo(new FeedState.Expired()));
        A.CallTo(() => _interactions.MarkFavoriteAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
        A.CallTo(() => _interactions.MarkSkipAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task VoteAsync_WhenFeedExhausted_ReturnsEmptyWithoutRecordingInteraction()
    {
        _sut.ToggleCategory(UserId, 0);
        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns([]);
        await _sut.StartFeedAsync(UserId);

        var state = await _sut.VoteAsync(UserId, like: true);

        Assert.That(state, Is.EqualTo(new FeedState.Empty(CanUndo: false)));
        A.CallTo(() => _interactions.MarkFavoriteAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task VoteAsync_WithLike_MarksFavoriteAdvancesCursorAndClearsUndo()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        var ev3 = EventTestData.RestoreEvent(id: 3L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2, ev3);

        // First dislike ev1 so CanUndo becomes true
        await _sut.VoteAsync(UserId, like: false);

        using var cts = new CancellationTokenSource();
        var state = await _sut.VoteAsync(UserId, like: true, cts.Token);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev3, CanUndo: false)));
        A.CallTo(() => _interactions.MarkFavoriteAsync(UserId, 2L, cts.Token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _interactions.MarkSkipAsync(UserId, 2L, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task VoteAsync_WithDislike_MarksSkipAdvancesCursorAndEnablesUndo()
    {
        using var cts = new CancellationTokenSource();
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);

        var state = await _sut.VoteAsync(UserId, like: false, cts.Token);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev2, CanUndo: true)));
        A.CallTo(() => _interactions.MarkSkipAsync(UserId, 1L, cts.Token)).MustHaveHappenedOnceExactly();
        A.CallTo(() => _interactions.MarkFavoriteAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task VoteAsync_WithDislikeOnLastCard_ReturnsEmptyWithCanUndoTrue()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1);

        var state = await _sut.VoteAsync(UserId, like: false);

        Assert.That(state, Is.EqualTo(new FeedState.Empty(CanUndo: true)));
    }

    [Test]
    public async Task VoteAsync_WithDislikeWhenNextCardMissing_SkipsMissingAndPreservesCanUndo()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        var ev3 = EventTestData.RestoreEvent(id: 3L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2, ev3);
        A.CallTo(() => _events.GetByIdAsync(2L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var state = await _sut.VoteAsync(UserId, like: false);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev3, CanUndo: true)));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task VoteAsync_WhenInteractionRepositoryThrows_DoesNotAdvanceCursor(bool like)
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);

        if (like)
        {
            A.CallTo(() => _interactions.MarkFavoriteAsync(UserId, 1L, A<CancellationToken>.Ignored))
                .Throws(new InvalidOperationException("DB down"));
        }
        else
        {
            A.CallTo(() => _interactions.MarkSkipAsync(UserId, 1L, A<CancellationToken>.Ignored))
                .Throws(new InvalidOperationException("DB down"));
        }

        Assert.ThrowsAsync<InvalidOperationException>(async () => await _sut.VoteAsync(UserId, like));

        var current = await _sut.CurrentAsync(UserId);
        Assert.That(current, Is.EqualTo(new FeedState.Card(ev1, CanUndo: false)));
    }

    [Test]
    public async Task NextAsync_WhenFeedNotStarted_ReturnsExpired()
    {
        var state = await _sut.NextAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Expired()));
    }

    [Test]
    public async Task NextAsync_AdvancesCursorClearsUndoAndDoesNotRecordInteraction()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        var ev3 = EventTestData.RestoreEvent(id: 3L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2, ev3);

        await _sut.VoteAsync(UserId, like: false);
        Fake.ClearRecordedCalls(_interactions);

        var state = await _sut.NextAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev3, CanUndo: false)));
        A.CallTo(() => _interactions.MarkFavoriteAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
        A.CallTo(() => _interactions.MarkSkipAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task GetCurrentForJoinAsync_WhenFeedNotStarted_ReturnsNullWithoutQueryingRepository()
    {
        var ev = await _sut.GetCurrentForJoinAsync(UserId);

        Assert.That(ev, Is.Null);
        A.CallTo(() => _events.GetByIdAsync(A<long>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task GetCurrentForJoinAsync_WhenFeedExhausted_ReturnsNull()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1);
        await _sut.NextAsync(UserId);

        var ev = await _sut.GetCurrentForJoinAsync(UserId);

        Assert.That(ev, Is.Null);
    }

    [Test]
    public async Task GetCurrentForJoinAsync_WhenFeedActive_ReturnsCurrentEvent()
    {
        using var cts = new CancellationTokenSource();
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1);
        A.CallTo(() => _events.GetByIdAsync(1L, cts.Token)).Returns(ev1);

        var actual = await _sut.GetCurrentForJoinAsync(UserId, cts.Token);

        Assert.That(actual, Is.SameAs(ev1));
    }

    [Test]
    public async Task UndoDislikeAsync_WhenFeedNotStarted_ReturnsExpiredWithoutRemovingSkip()
    {
        var state = await _sut.UndoDislikeAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Expired()));
        A.CallTo(() => _interactions.RemoveSkipAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task UndoDislikeAsync_WhenCannotUndo_ReturnsCurrentCardWithoutRemovingSkip()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1);

        var state = await _sut.UndoDislikeAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev1, CanUndo: false)));
        A.CallTo(() => _interactions.RemoveSkipAsync(A<long>.Ignored, A<long>.Ignored, A<CancellationToken>.Ignored))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task UndoDislikeAsync_AfterDislike_RemovesSkipAndRestoresPreviousCard()
    {
        using var cts = new CancellationTokenSource();
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);
        await _sut.VoteAsync(UserId, like: false);

        A.CallTo(() => _events.GetByIdAsync(1L, cts.Token)).Returns(ev1);

        var state = await _sut.UndoDislikeAsync(UserId, cts.Token);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev1, CanUndo: false)));
        A.CallTo(() => _interactions.RemoveSkipAsync(UserId, 1L, cts.Token)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task UndoDislikeAsync_AfterDislikeOnLastCard_RestoresCardFromEmptyState()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1);

        var emptyState = await _sut.VoteAsync(UserId, like: false);
        Assert.That(emptyState, Is.EqualTo(new FeedState.Empty(CanUndo: true)));

        var restored = await _sut.UndoDislikeAsync(UserId);

        Assert.That(restored, Is.EqualTo(new FeedState.Card(ev1, CanUndo: false)));
        A.CallTo(() => _interactions.RemoveSkipAsync(UserId, 1L, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task UndoDislikeAsync_WhenDislikedEventWasDeleted_RemovesSkipAndResolvesNextExistingCard()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);
        await _sut.VoteAsync(UserId, like: false);

        A.CallTo(() => _events.GetByIdAsync(1L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var state = await _sut.UndoDislikeAsync(UserId);

        Assert.That(state, Is.EqualTo(new FeedState.Card(ev2, CanUndo: false)));
        A.CallTo(() => _interactions.RemoveSkipAsync(UserId, 1L, A<CancellationToken>.Ignored))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task UndoDislikeAsync_WhenRemoveSkipThrows_KeepsCanUndoTrue()
    {
        var ev1 = EventTestData.RestoreEvent(id: 1L, ownerId: 500L);
        var ev2 = EventTestData.RestoreEvent(id: 2L, ownerId: 500L);
        await StartFeedWithEventsAsync(ev1, ev2);
        await _sut.VoteAsync(UserId, like: false);

        A.CallTo(() => _interactions.RemoveSkipAsync(UserId, 1L, A<CancellationToken>.Ignored))
            .Throws(new InvalidOperationException("DB error"));

        Assert.ThrowsAsync<InvalidOperationException>(async () => await _sut.UndoDislikeAsync(UserId));

        var current = await _sut.CurrentAsync(UserId);
        Assert.That(current, Is.EqualTo(new FeedState.Card(ev2, CanUndo: true)));
    }

    private async Task StartFeedWithEventsAsync(params Event[] events)
    {
        _sut.ToggleCategory(UserId, 0);
        A.CallTo(() => _events.GetFeedIdsAsync(UserId, A<FeedFilter>.Ignored, A<CancellationToken>.Ignored))
            .Returns(events.Select(e => e.Id).ToList());
        foreach (var ev in events)
        {
            A.CallTo(() => _events.GetByIdAsync(ev.Id, A<CancellationToken>.Ignored)).Returns(ev);
        }

        var result = await _sut.StartFeedAsync(UserId);
        Assert.That(result.IsSuccess, Is.True);
    }
}
