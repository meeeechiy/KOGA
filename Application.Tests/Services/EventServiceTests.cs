using Application.Repositories;
using Application.Services;
using Application.Tests.TestHelpers;
using Domain.Entities;
using Domain.Errors;
using FakeItEasy;

namespace Application.Tests.Services;

[TestFixture]
public sealed class EventServiceTests
{
    private IEventRepository _events = null!;
    private EventService _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _events = A.Fake<IEventRepository>();
        _sut = new EventService(_events);
    }

    [Test]
    public async Task GetMyEventsAsync_DelegatesToRepositoryAndForwardsCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        IReadOnlyList<Event> expected = [EventTestData.RestoreEvent(id: 1, ownerId: 10), EventTestData.RestoreEvent(id: 2, ownerId: 10)];
        A.CallTo(() => _events.GetByOwnerAsync(10L, cts.Token)).Returns(expected);

        var actual = await _sut.GetMyEventsAsync(10L, cts.Token);

        Assert.That(actual, Is.SameAs(expected));
        A.CallTo(() => _events.GetByOwnerAsync(10L, cts.Token)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task GetOwnedAsync_WhenEventDoesNotExist_ReturnsNotFound()
    {
        A.CallTo(() => _events.GetByIdAsync(42L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var result = await _sut.GetOwnedAsync(10L, 42L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.NotFound));
    }

    [Test]
    public async Task GetOwnedAsync_WhenEventOwnedByAnotherUser_ReturnsNotOwner()
    {
        var ev = EventTestData.RestoreEvent(id: 42L, ownerId: 999L);
        A.CallTo(() => _events.GetByIdAsync(42L, A<CancellationToken>.Ignored)).Returns(ev);

        var result = await _sut.GetOwnedAsync(10L, 42L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.NotOwner));
    }

    [Test]
    public async Task GetOwnedAsync_WhenEventOwnedByUser_ReturnsOkWithEvent()
    {
        using var cts = new CancellationTokenSource();
        var ev = EventTestData.RestoreEvent(id: 42L, ownerId: 10L);
        A.CallTo(() => _events.GetByIdAsync(42L, cts.Token)).Returns(ev);

        var result = await _sut.GetOwnedAsync(10L, 42L, cts.Token);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(ev));
    }

    [Test]
    public async Task DeleteOwnedAsync_WhenEventDoesNotExist_ReturnsNotFoundAndDoesNotDelete()
    {
        A.CallTo(() => _events.GetByIdAsync(42L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var result = await _sut.DeleteOwnedAsync(10L, 42L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.NotFound));
        A.CallTo(() => _events.DeleteAsync(A<long>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task DeleteOwnedAsync_WhenEventOwnedByAnotherUser_ReturnsNotOwnerAndDoesNotDelete()
    {
        var ev = EventTestData.RestoreEvent(id: 42L, ownerId: 999L);
        A.CallTo(() => _events.GetByIdAsync(42L, A<CancellationToken>.Ignored)).Returns(ev);

        var result = await _sut.DeleteOwnedAsync(10L, 42L);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error, Is.EqualTo(EventErrors.NotOwner));
    }

    [Test]
    public async Task DeleteOwnedAsync_WhenEventOwnedByUser_DeletesEventAndReturnsOk()
    {
        using var cts = new CancellationTokenSource();
        var ev = EventTestData.RestoreEvent(id: 42L, ownerId: 10L);
        A.CallTo(() => _events.GetByIdAsync(42L, cts.Token)).Returns(ev);

        var result = await _sut.DeleteOwnedAsync(10L, 42L, cts.Token);

        Assert.That(result.IsSuccess, Is.True);
        A.CallTo(() => _events.DeleteAsync(42L, cts.Token)).MustHaveHappenedOnceExactly();
    }
}
