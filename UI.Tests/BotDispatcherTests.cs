using Application.Metrics;
using Application.Repositories;
using FakeItEasy;
using Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using UI.Handlers.Wizard;
using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class BotDispatcherTests
{
    private sealed class TestFixtureContext
    {
        public FakeStateStore States { get; } = new();
        public BotStateMachine StateMachine { get; }
        public IUserRepository Users { get; } = A.Fake<IUserRepository>();
        public IEventRepository Events { get; } = A.Fake<IEventRepository>();
        public IBotPort Bot { get; } = A.Fake<IBotPort>();
        public IMetricsTracker Tracker { get; } = A.Fake<IMetricsTracker>();
        public IMetricsReader Reader { get; } = A.Fake<IMetricsReader>();
        public StatsHandler Stats { get; }
        public WizardMessageHandler WizardMessages { get; }

        public TestFixtureContext(params long[] adminIds)
        {
            StateMachine = new BotStateMachine(States);
            var metrics = new MetricsService(Tracker, Reader, States);
            var screen = new ScreenHelper(Bot);
            Stats = new StatsHandler(metrics, Options.Create(new AdminOptions { AdminIds = [..adminIds] }), Bot, screen);
            var wizard = UiTestData.CreateWizardEngine(States, Events, Tracker);
            WizardMessages = new WizardMessageHandler(wizard, new WizardView(Bot, screen));
        }

        public BotDispatcher CreateDispatcher(params ICallbackHandler[] callbacks) =>
            new(
                callbacks,
                WizardMessages,
                Stats,
                new MetricsService(Tracker, Reader, States),
                StateMachine,
                Bot,
                NullLogger<BotDispatcher>.Instance,
                Users);
    }

    [Test]
    public async Task DispatchAsync_Callback_UpsertsTracksAndTransitionsState()
    {
        var ctx = new TestFixtureContext();
        var handler = A.Fake<ICallbackHandler>();
        A.CallTo(() => handler.CanHandle("manage")).Returns(true);
        A.CallTo(() => handler.HandleAsync(A<IncomingCallback>._, A<CancellationToken>._))
            .Returns(BotState.ManageEvents);
        var dispatcher = ctx.CreateDispatcher(handler);
        var cb = UiTestData.Callback("manage");

        await dispatcher.DispatchAsync(new IncomingUpdate(null, cb));

        A.CallTo(() => ctx.Users.UpsertAsync(cb.UserId, cb.ChatId, A<CancellationToken>._)).MustHaveHappenedOnceExactly();
        A.CallTo(() => ctx.Tracker.TrackAsync(cb.UserId, MetricEventType.Activity, null, null, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        Assert.That(ctx.StateMachine.GetState(cb.UserId), Is.EqualTo(BotState.ManageEvents));
    }

    [Test]
    public async Task DispatchAsync_StatsCallback_DoesNotTrackActivity()
    {
        var ctx = new TestFixtureContext(10L);
        A.CallTo(() => ctx.Reader.GetSummaryAsync(A<MetricsPeriod>._, A<CancellationToken>._))
            .Returns(new MetricsSummary(MetricsPeriod.Last7Days, 0, 0, 0, 0, 0, 0, 0, 0, 0));
        var dispatcher = ctx.CreateDispatcher(ctx.Stats);
        var cb = UiTestData.Callback("stats:7", userId: 10L);

        await dispatcher.DispatchAsync(new IncomingUpdate(null, cb));

        A.CallTo(() => ctx.Tracker.TrackAsync(A<long>._, MetricEventType.Activity, A<long?>._, A<string?>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task DispatchAsync_UnknownCallback_AnswersEmpty()
    {
        var ctx = new TestFixtureContext();
        var dispatcher = ctx.CreateDispatcher();
        var cb = UiTestData.Callback("unknown:1");

        await dispatcher.DispatchAsync(new IncomingUpdate(null, cb));

        A.CallTo(() => ctx.Bot.AnswerCallbackAsync(cb.CallbackId, null, false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [TestCase("/start")]
    [TestCase("/menu")]
    public async Task DispatchAsync_StartOrMenuCommand_ResetsStateAndSendsHomeMenu(string command)
    {
        var ctx = new TestFixtureContext();
        ctx.StateMachine.TransitionTo(10, BotState.Feed);
        A.CallTo(() => ctx.Users.IsNotificationsEnabledAsync(10, A<CancellationToken>._)).Returns(false);
        var dispatcher = ctx.CreateDispatcher();

        await dispatcher.DispatchAsync(new IncomingUpdate(UiTestData.Message(command, userId: 10), null));

        Assert.That(ctx.StateMachine.GetState(10), Is.EqualTo(BotState.MainMenu));
        A.CallTo(() => ctx.Bot.SendTextAsync(
                100,
                EventFormatter.HomeText,
                A<BotKeyboard>.That.Matches(kb =>
                    UiTestData.FlattenButtons(kb).Any(b => b.CallbackData == "menu:notify" && b.Text.Contains("выкл"))),
                A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task DispatchAsync_AdminStatsCommand_DoesNotTrackActivity()
    {
        var ctx = new TestFixtureContext(10L);
        A.CallTo(() => ctx.Reader.GetSummaryAsync(MetricsPeriod.Last7Days, A<CancellationToken>._))
            .Returns(new MetricsSummary(MetricsPeriod.Last7Days, 0, 0, 0, 0, 0, 0, 0, 0, 0));
        var dispatcher = ctx.CreateDispatcher(ctx.Stats);

        await dispatcher.DispatchAsync(new IncomingUpdate(UiTestData.Message("/stats", userId: 10L), null));

        A.CallTo(() => ctx.Tracker.TrackAsync(A<long>._, MetricEventType.Activity, A<long?>._, A<string?>._, A<CancellationToken>._))
            .MustNotHaveHappened();
        A.CallTo(() => ctx.Bot.SendTextAsync(100, A<string>.That.Contains("Метрики КОГА"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task DispatchAsync_MessageInWizardState_ForwardsToWizardAndUpdatesState()
    {
        var ctx = new TestFixtureContext();
        var wizard = UiTestData.CreateWizardEngine(ctx.States, ctx.Events, ctx.Tracker);
        wizard.StartCreate(10);
        ctx.StateMachine.TransitionTo(10, BotState.Wizard);
        var dispatcher = ctx.CreateDispatcher();

        await dispatcher.DispatchAsync(new IncomingUpdate(UiTestData.Message("Моё событие", userId: 10), null));

        Assert.That(wizard.CurrentStep(10)?.Key, Is.EqualTo(Application.Wizard.WizardStepKey.Category));
        Assert.That(ctx.StateMachine.GetState(10), Is.EqualTo(BotState.Wizard));
    }

    [Test]
    public async Task DispatchAsync_MessageOutsideWizardState_DoesNotProcessWizard()
    {
        var ctx = new TestFixtureContext();
        var wizard = UiTestData.CreateWizardEngine(ctx.States, ctx.Events, ctx.Tracker);
        wizard.StartCreate(10);
        ctx.StateMachine.TransitionTo(10, BotState.Feed);
        var dispatcher = ctx.CreateDispatcher();

        await dispatcher.DispatchAsync(new IncomingUpdate(UiTestData.Message("Случайный текст", userId: 10), null));

        A.CallTo(() => ctx.Bot.SendTextAsync(A<long>._, A<string>._, A<BotKeyboard?>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task DispatchAsync_WhenHandlerThrows_SendsErrorAlertOrMessage()
    {
        var ctx = new TestFixtureContext();
        var handler = A.Fake<ICallbackHandler>();
        A.CallTo(() => handler.CanHandle("boom")).Returns(true);
        A.CallTo(() => handler.HandleAsync(A<IncomingCallback>._, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("boom"));
        A.CallTo(() => ctx.Users.UpsertAsync(20, 200, A<CancellationToken>._))
            .ThrowsAsync(new InvalidOperationException("db boom"));
        var dispatcher = ctx.CreateDispatcher(handler);

        await dispatcher.DispatchAsync(new IncomingUpdate(null, UiTestData.Callback("boom", userId: 10, chatId: 100)));
        await dispatcher.DispatchAsync(new IncomingUpdate(UiTestData.Message("hi", userId: 20, chatId: 200), null));

        A.CallTo(() => ctx.Bot.AnswerCallbackAsync("cb-1", A<string>.That.Contains("ошибка"), true, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => ctx.Bot.SendTextAsync(200, A<string>.That.Contains("/start"), null, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public void DispatchAsync_WhenCancelled_RethrowsOperationCanceledException()
    {
        var ctx = new TestFixtureContext();
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        A.CallTo(() => ctx.Users.UpsertAsync(A<long>._, A<long>._, cts.Token))
            .ThrowsAsync(new OperationCanceledException(cts.Token));
        var dispatcher = ctx.CreateDispatcher();

        Assert.ThrowsAsync<OperationCanceledException>(() =>
            dispatcher.DispatchAsync(new IncomingUpdate(null, UiTestData.Callback("menu")), cts.Token));
    }
}
