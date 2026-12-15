using Application.Repositories;
using Application.Tests.TestHelpers;
using Application.Wizard;
using Application.Wizard.WizardSteps;
using Domain.Entities;
using Domain.Errors;
using Domain.ValueObjects;
using FakeItEasy;

namespace Application.Tests.Wizard;

[TestFixture]
public sealed class WizardEngineTests
{
    private const long UserId = 100L;

    private IEventRepository _events = null!;
    private FakeStateStore _states = null!;
    private WizardEngine _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _events = A.Fake<IEventRepository>();
        _states = new FakeStateStore();
        _sut = new WizardEngine(EventTestData.AllWizardSteps(), _states, _events);
    }

    [Test]
    public void Constructor_WithEmptySteps_ThrowsArgumentException()
    {
        Assert.That(
            () => new WizardEngine([], _states, _events),
            Throws.ArgumentException);
    }

    [Test]
    public void Constructor_OrdersStepsByOrderAscending()
    {
        var shuffled = EventTestData.AllWizardSteps().Reverse().ToArray();
        var engine = new WizardEngine(shuffled, _states, _events);

        var actualKeys = engine.OrderedSteps.Select(s => s.Key).ToArray();
        WizardStepKey[] expectedKeys =
        [
            WizardStepKey.Title,
            WizardStepKey.Category,
            WizardStepKey.Date,
            WizardStepKey.Photo,
            WizardStepKey.Description,
            WizardStepKey.People,
            WizardStepKey.Group
        ];

        Assert.That(actualKeys, Is.EqualTo(expectedKeys));
    }

    [Test]
    public void AllRealSteps_CoverEveryWizardStepKeyWithUniqueAscendingOrders()
    {
        var allEnumKeys = Enum.GetValues<WizardStepKey>();
        var registeredKeys = _sut.OrderedSteps.Select(s => s.Key).ToArray();
        var orders = _sut.OrderedSteps.Select(s => s.Order).ToArray();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(registeredKeys, Is.EquivalentTo(allEnumKeys));
            Assert.That(orders, Is.Unique);
            Assert.That(orders, Is.Ordered.Ascending);
        }
    }

    [Test]
    public void StartCreate_StartsAtFirstStepAndReplacesExistingSession()
    {
        _states.GetOrCreate(UserId).StartWizard(new EditWizardSession(10L, WizardStepKey.Group));

        var first = _sut.StartCreate(UserId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.Key, Is.EqualTo(WizardStepKey.Title));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Title));
            Assert.That(_states.GetOrCreate(UserId).Wizard, Is.InstanceOf<CreateWizardSession>());
        }
    }

    [Test]
    public void CurrentStep_WhenNoWizardActive_ReturnsNull()
    {
        Assert.That(_sut.CurrentStep(UserId), Is.Null);
    }

    [Test]
    public void Cancel_ClearsWizardWithoutAffectingFeedOrCategories()
    {
        var session = _states.GetOrCreate(UserId);
        session.Categories.Toggle(EventTestData.CategoryAt(0));
        session.StartFeed([1L, 2L]);
        _sut.StartCreate(UserId);

        _sut.Cancel(UserId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
            Assert.That(session.Categories.IsEmpty, Is.False);
            Assert.That(session.Feed?.CurrentId, Is.EqualTo(1L));
        }
    }

    [Test]
    public async Task StartEditAsync_WhenEventNotFound_FailsWithNotFoundAndDoesNotStartWizard()
    {
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored)).Returns((Event?)null);

        var result = await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Title);

        Assert.That(result.IsFailure, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Error, Is.EqualTo(EventErrors.NotFound));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }
    }

    [Test]
    public async Task StartEditAsync_WhenEventOwnedByAnotherUser_FailsWithNotOwnerAndDoesNotStartWizard()
    {
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: 999L);
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored)).Returns(ev);

        var result = await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Title);

        Assert.That(result.IsFailure, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Error, Is.EqualTo(EventErrors.NotOwner));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }
    }

    [Test]
    public async Task StartEditAsync_WhenStepKeyUnknown_FailsWithUnknownStepAndDoesNotStartWizard()
    {
        var partialEngine = new WizardEngine([new TitleStep()], _states, _events);
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: UserId);
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored)).Returns(ev);

        var result = await partialEngine.StartEditAsync(UserId, 10L, WizardStepKey.Group);

        Assert.That(result.IsFailure, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Error, Is.EqualTo(WizardErrors.UnknownStep));
            Assert.That(partialEngine.CurrentStep(UserId), Is.Null);
        }
    }

    [Test]
    public async Task StartEditAsync_WhenValid_StartsEditSessionAndReturnsStep()
    {
        using var cts = new CancellationTokenSource();
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: UserId);
        A.CallTo(() => _events.GetByIdAsync(10L, cts.Token)).Returns(ev);

        var result = await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Description, cts.Token);

        Assert.That(result.IsSuccess, Is.True);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value.Key, Is.EqualTo(WizardStepKey.Description));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Description));
            Assert.That(_states.GetOrCreate(UserId).Wizard, Is.InstanceOf<EditWizardSession>());
        }
    }

    [Test]
    public async Task ProcessAsync_WhenNoWizardActive_ReturnsInactive()
    {
        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("hello"));

        Assert.That(outcome, Is.EqualTo(new WizardOutcome.Inactive()));
    }

    [Test]
    public async Task ProcessAsync_WhenSkipSentToNonSkippableStep_ReturnsStepNotSkippableWithoutAdvancing()
    {
        _sut.StartCreate(UserId);

        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Skip());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(new WizardOutcome.ValidationFailed(WizardErrors.StepNotSkippable)));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Title));
        }
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_FullSevenStepsWithAllFields_AddsEventAndClearsWizard()
    {
        using var cts = new CancellationTokenSource();
        var futureDate = EventTestData.FutureDate(10);
        Event? savedEvent = null;

        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, cts.Token))
            .Invokes((Event ev, CancellationToken _) => savedEvent = ev)
            .Returns(77L);

        var firstStep = _sut.StartCreate(UserId);
        Assert.That(firstStep.Key, Is.EqualTo(WizardStepKey.Title));

        var o1 = await _sut.ProcessAsync(UserId, new WizardInput.Text("Турнир по настолкам"), cts.Token);
        Assert.That(o1, Is.InstanceOf<WizardOutcome.NextStep>());
        Assert.That(((WizardOutcome.NextStep)o1).Step.Key, Is.EqualTo(WizardStepKey.Category));

        var o2 = await _sut.ProcessAsync(UserId, new WizardInput.Choice(1), cts.Token);
        Assert.That(((WizardOutcome.NextStep)o2).Step.Key, Is.EqualTo(WizardStepKey.Date));

        var o3 = await _sut.ProcessAsync(UserId, new WizardInput.Text(EventTestData.FormatDate(futureDate)), cts.Token);
        Assert.That(((WizardOutcome.NextStep)o3).Step.Key, Is.EqualTo(WizardStepKey.Photo));

        var o4 = await _sut.ProcessAsync(UserId, new WizardInput.Photo("photo_999"), cts.Token);
        Assert.That(((WizardOutcome.NextStep)o4).Step.Key, Is.EqualTo(WizardStepKey.Description));

        var o5 = await _sut.ProcessAsync(UserId, new WizardInput.Text("Берём хорошее настроение"), cts.Token);
        Assert.That(((WizardOutcome.NextStep)o5).Step.Key, Is.EqualTo(WizardStepKey.People));

        var o6 = await _sut.ProcessAsync(UserId, new WizardInput.Text("8"), cts.Token);
        Assert.That(((WizardOutcome.NextStep)o6).Step.Key, Is.EqualTo(WizardStepKey.Group));

        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();

        var finalOutcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("https://t.me/board_tournament"), cts.Token);

        Assert.That(finalOutcome, Is.EqualTo(new WizardOutcome.Created()));
        Assert.That(_sut.CurrentStep(UserId), Is.Null);
        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, cts.Token)).MustHaveHappenedOnceExactly();

        Assert.That(savedEvent, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(savedEvent!.OwnerId, Is.EqualTo(UserId));
            Assert.That(savedEvent.Title.Value, Is.EqualTo("Турнир по настолкам"));
            Assert.That(savedEvent.Category, Is.SameAs(Category.All[1]));
            Assert.That(savedEvent.Date?.Value, Is.EqualTo(futureDate));
            Assert.That(savedEvent.PhotoFileId, Is.EqualTo("photo_999"));
            Assert.That(savedEvent.Description.Value, Is.EqualTo("Берём хорошее настроение"));
            Assert.That(savedEvent.PeopleCount.Value, Is.EqualTo(8));
            Assert.That(savedEvent.GroupLink?.Value, Is.EqualTo("https://t.me/board_tournament"));
        }
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_SkippingOptionalDateAndPhoto_AddsEventWithNullOptionalFields()
    {
        Event? savedEvent = null;
        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored))
            .Invokes((Event ev, CancellationToken _) => savedEvent = ev)
            .Returns(1L);

        _sut.StartCreate(UserId);
        await _sut.ProcessAsync(UserId, new WizardInput.Text("Прогулка в парке"));
        await _sut.ProcessAsync(UserId, new WizardInput.Choice(5));
        await _sut.ProcessAsync(UserId, new WizardInput.Skip());
        await _sut.ProcessAsync(UserId, new WizardInput.Skip());
        await _sut.ProcessAsync(UserId, new WizardInput.Text("Гуляем и пьём кофе"));
        await _sut.ProcessAsync(UserId, new WizardInput.Text("4"));
        var finalOutcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("https://t.me/park_walk"));

        Assert.That(finalOutcome, Is.EqualTo(new WizardOutcome.Created()));
        Assert.That(savedEvent, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(savedEvent!.Date, Is.Null);
            Assert.That(savedEvent.PhotoFileId, Is.Null);
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_ValidationErrorKeepsCurrentStepAndAllowsRetry()
    {
        _sut.StartCreate(UserId);

        var failed = await _sut.ProcessAsync(UserId, new WizardInput.Text("   "));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(failed, Is.EqualTo(new WizardOutcome.ValidationFailed(EventErrors.InvalidTitle)));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Title));
        }

        var retried = await _sut.ProcessAsync(UserId, new WizardInput.Text("Исправленное название"));
        Assert.That(retried, Is.InstanceOf<WizardOutcome.NextStep>());
        using (Assert.EnterMultipleScope())
        {
            Assert.That(((WizardOutcome.NextStep)retried).Step.Key, Is.EqualTo(WizardStepKey.Category));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Category));
        }
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_WhenDraftIncompleteOnFinalStep_FailsWithoutAddingOrClearingWizard()
    {
        var incompleteEngine = new WizardEngine([new TitleStep()], _states, _events);
        incompleteEngine.StartCreate(UserId);

        var outcome = await incompleteEngine.ProcessAsync(UserId, new WizardInput.Text("Только название"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(new WizardOutcome.ValidationFailed(WizardErrors.IncompleteDraft)));
            Assert.That(incompleteEngine.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Title));
        }

        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_WhenOwnerIdInvalidOnFinalStep_FailsWithInvalidOwnerId()
    {
        const long invalidUserId = 0L;
        _sut.StartCreate(invalidUserId);
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Text("Встреча"));
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Choice(0));
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Skip());
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Skip());
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Text("Описание"));
        await _sut.ProcessAsync(invalidUserId, new WizardInput.Text("5"));

        var outcome = await _sut.ProcessAsync(invalidUserId, new WizardInput.Text("https://t.me/test_chat"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(new WizardOutcome.ValidationFailed(EventErrors.InvalidOwnerId)));
            Assert.That(_sut.CurrentStep(invalidUserId)?.Key, Is.EqualTo(WizardStepKey.Group));
        }

        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task ProcessAsync_CreateFlow_WhenAddAsyncThrows_DoesNotClearWizard()
    {
        A.CallTo(() => _events.AddAsync(A<Event>.Ignored, A<CancellationToken>.Ignored))
            .Throws(new InvalidOperationException("DB unavailable"));

        _sut.StartCreate(UserId);
        await _sut.ProcessAsync(UserId, new WizardInput.Text("Встреча"));
        await _sut.ProcessAsync(UserId, new WizardInput.Choice(0));
        await _sut.ProcessAsync(UserId, new WizardInput.Skip());
        await _sut.ProcessAsync(UserId, new WizardInput.Skip());
        await _sut.ProcessAsync(UserId, new WizardInput.Text("Описание"));
        await _sut.ProcessAsync(UserId, new WizardInput.Text("5"));

        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _sut.ProcessAsync(UserId, new WizardInput.Text("https://t.me/test_chat")));

        Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.Group));
    }

    [Test]
    public async Task ProcessAsync_EditFlow_WhenEventDeletedBeforeSubmit_ClearsWizardAndReturnsNotFound()
    {
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: UserId);
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored))
            .ReturnsNextFromSequence(ev, null);

        var start = await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Title);
        Assert.That(start.IsSuccess, Is.True);

        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("Новое название"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(new WizardOutcome.NotFound()));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }

        A.CallTo(() => _events.UpdateAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task ProcessAsync_EditFlow_WhenEventNotOwnedAnymore_ClearsWizardAndReturnsNotFound()
    {
        var ownedEvent = EventTestData.RestoreEvent(id: 10L, ownerId: UserId);
        var foreignEvent = EventTestData.RestoreEvent(id: 10L, ownerId: 999L);
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored))
            .ReturnsNextFromSequence(ownedEvent, foreignEvent);

        await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Title);

        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("Новое название"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(new WizardOutcome.NotFound()));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }

        A.CallTo(() => _events.UpdateAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();
    }

    [Test]
    public async Task ProcessAsync_EditFlow_WhenValidationFails_KeepsWizardActiveAndAllowsRetry()
    {
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: UserId, peopleCount: 5);
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored)).Returns(ev);

        await _sut.StartEditAsync(UserId, 10L, WizardStepKey.People);

        var failed = await _sut.ProcessAsync(UserId, new WizardInput.Text("999"));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(failed, Is.EqualTo(new WizardOutcome.ValidationFailed(EventErrors.InvalidPeopleCount)));
            Assert.That(_sut.CurrentStep(UserId)?.Key, Is.EqualTo(WizardStepKey.People));
            Assert.That(ev.PeopleCount.Value, Is.EqualTo(5));
        }

        A.CallTo(() => _events.UpdateAsync(A<Event>.Ignored, A<CancellationToken>.Ignored)).MustNotHaveHappened();

        var updated = await _sut.ProcessAsync(UserId, new WizardInput.Text("12"));
        Assert.That(updated, Is.EqualTo(new WizardOutcome.Updated(ev)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ev.PeopleCount.Value, Is.EqualTo(12));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }

        A.CallTo(() => _events.UpdateAsync(ev, A<CancellationToken>.Ignored)).MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task ProcessAsync_EditFlow_WithValidInput_UpdatesEventClearsWizardAndForwardsToken()
    {
        using var cts = new CancellationTokenSource();
        var ev = EventTestData.RestoreEvent(id: 10L, ownerId: UserId, title: "Старое");
        A.CallTo(() => _events.GetByIdAsync(10L, cts.Token)).Returns(ev);

        await _sut.StartEditAsync(UserId, 10L, WizardStepKey.Title, cts.Token);

        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Text("Обновлённое"), cts.Token);

        Assert.That(outcome, Is.InstanceOf<WizardOutcome.Updated>());
        var updated = (WizardOutcome.Updated)outcome;
        using (Assert.EnterMultipleScope())
        {
            Assert.That(updated.Event, Is.SameAs(ev));
            Assert.That(ev.Title.Value, Is.EqualTo("Обновлённое"));
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
        }

        A.CallTo(() => _events.UpdateAsync(ev, cts.Token)).MustHaveHappenedOnceExactly();
    }

    [TestCase(WizardStepKey.Date)]
    [TestCase(WizardStepKey.Photo)]
    public async Task ProcessAsync_EditFlow_SkipOnSkippableStep_ClearsFieldAndUpdatesEvent(WizardStepKey stepKey)
    {
        var ev = EventTestData.RestoreEvent(
            id: 10L,
            ownerId: UserId,
            date: EventTestData.FutureEventDate(5),
            photoFileId: "photo_existing");
        A.CallTo(() => _events.GetByIdAsync(10L, A<CancellationToken>.Ignored)).Returns(ev);

        await _sut.StartEditAsync(UserId, 10L, stepKey);

        var outcome = await _sut.ProcessAsync(UserId, new WizardInput.Skip());

        Assert.That(outcome, Is.EqualTo(new WizardOutcome.Updated(ev)));
        using (Assert.EnterMultipleScope())
        {
            Assert.That(_sut.CurrentStep(UserId), Is.Null);
            if (stepKey == WizardStepKey.Date)
                Assert.That(ev.Date, Is.Null);
            else
                Assert.That(ev.PhotoFileId, Is.Null);
        }

        A.CallTo(() => _events.UpdateAsync(ev, A<CancellationToken>.Ignored)).MustHaveHappenedOnceExactly();
    }
}
