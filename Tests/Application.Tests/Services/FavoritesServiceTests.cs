using Application.Repositories;
using Application.Services;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Errors;
using FakeItEasy;

namespace Application.Tests.Services;

[TestFixture]
public sealed class FavoritesServiceTests
{
    private IInteractionRepository _interactions = null!;
    private FavoritesService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _interactions = A.Fake<IInteractionRepository>();
        _sut = new FavoritesService(_interactions);
    }

    [Test]
    public async Task GetFavoritesAsync_DelegatesToRepositoryAndForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        IReadOnlyList<Event> expected = [EventTestData.RestoreEvent(id: 5L, ownerId: 20L)];
        A.CallTo(() => _interactions.GetFavoritesAsync(10L, cts.Token)).Returns(expected);

        var actual = await _sut.GetFavoritesAsync(10L, cts.Token);

        Assert.That(actual, Is.SameAs(expected));
        A.CallTo(() => _interactions.GetFavoritesAsync(10L, cts.Token)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task UnfavoriteAsync_CallsRemoveFavoriteAndSkipWithCancellationToken()
    {
        using var cts = new CancellationTokenSource();

        await _sut.UnfavoriteAsync(10L, 55L, cts.Token);

        A.CallTo(() => _interactions.RemoveFavoriteAndSkipAsync(10L, 55L, cts.Token)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task GetFavoriteAsync_WhenNotFound_ReturnsNotFoundFailure()
    {
        A.CallTo(() => _interactions.GetFavoriteAsync(10L, 55L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var result = await _sut.GetFavoriteAsync(10L, 55L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.NotFound));
    }

    [Test]
    public async Task GetFavoriteAsync_WhenFound_ReturnsOkWithEvent()
    {
        using var cts = new CancellationTokenSource();
        var ev = EventTestData.RestoreEvent(id: 55L, ownerId: 20L);
        A.CallTo(() => _interactions.GetFavoriteAsync(10L, 55L, cts.Token)).Returns(ev);

        var result = await _sut.GetFavoriteAsync(10L, 55L, cts.Token);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(ev));
    }
}
