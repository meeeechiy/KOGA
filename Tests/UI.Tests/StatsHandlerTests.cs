using Application.Metrics;
using Application.Sessions;
using FakeItEasy;
using Infrastructure;
using Microsoft.Extensions.Options;
using UI.Tests.TestHelpers;

namespace UI.Tests;

[TestFixture]
public sealed class StatsHandlerTests
{
    private static StatsHandler CreateHandler(
        out IMetricsReader reader,
        out IBotPort bot,
        params long[] adminIds)
    {
        var tracker = A.Fake<IMetricsTracker>();
        reader = A.Fake<IMetricsReader>();
        var states = new FakeStateStore();
        var metricsService = new MetricsService(tracker, reader, states);
        var opts = Options.Create(new AdminOptions { AdminIds = [..adminIds] });
        bot = A.Fake<IBotPort>();
        return new StatsHandler(metricsService, opts, bot, new ScreenHelper(bot));
    }

    [Test]
    public void AdminOptions_ParseIds_HandlesDelimitersAndInvalidValues()
    {
        var parsed = AdminOptions.ParseIds("123, 456;0 -5 abc 789");

        Assert.That(parsed, Is.EquivalentTo(new[] { 123L, 456L, 789L }));
        Assert.That(AdminOptions.ParseIds(null), Is.Empty);
    }

    [TestCase("30", MetricsPeriod.Last30Days)]
    [TestCase("month", MetricsPeriod.Last30Days)]
    [TestCase("all", MetricsPeriod.AllTime)]
    [TestCase("все", MetricsPeriod.AllTime)]
    [TestCase("всё", MetricsPeriod.AllTime)]
    [TestCase("7", MetricsPeriod.Last7Days)]
    [TestCase(null, MetricsPeriod.Last7Days)]
    [TestCase("unknown", MetricsPeriod.Last7Days)]
    public void StatsFormatter_ParsePeriod_MapsTokens(string? token, MetricsPeriod expected)
    {
        Assert.That(StatsFormatter.ParsePeriod(token), Is.EqualTo(expected));
    }

    [Test]
    public void StatsFormatter_FormatAndKeyboard_RenderSummaryAndActiveMarker()
    {
        var summary = new MetricsSummary(
            MetricsPeriod.Last30Days,
            ActiveUsers: 10,
            ReturningUsers: 3,
            EventsCreated: 5,
            CardsViewed: 25,
            CardsLiked: 8,
            CardsDisliked: 4,
            TotalJoinClicks: 7,
            UniqueJoinPairs: 6,
            UniqueJoinUsers: 5);

        var html = StatsFormatter.Format(summary);
        var buttons = UiTestData.FlattenButtons(StatsFormatter.Keyboard(MetricsPeriod.Last30Days));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(html, Does.Contain("Последние 30 дней"));
            Assert.That(html, Does.Contain("10"));
            Assert.That(html, Does.Contain("30.0%"));
            Assert.That(html, Does.Contain("2.5"));
            Assert.That(buttons.Any(b => b.CallbackData == "stats:30" && b.Text.StartsWith("✅ ")), Is.True);
            Assert.That(buttons.Any(b => b.CallbackData == "menu"), Is.True);
        }
    }

    [Test]
    public async Task HandleAsync_WhenNotAdmin_DoesNotQueryMetricsOrEditMessage()
    {
        var handler = CreateHandler(out var reader, out var bot, 999L);
        var cb = UiTestData.Callback("stats:7", userId: 10);

        var result = await handler.HandleAsync(cb);

        Assert.That(result, Is.Null);
        A.CallTo(() => bot.AnswerCallbackAsync(cb.CallbackId, null, false, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => reader.GetSummaryAsync(A<MetricsPeriod>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Test]
    public async Task HandleAsync_WhenAdmin_ReadsMetricsAndReplacesScreen()
    {
        var handler = CreateHandler(out var reader, out var bot, 10L);
        A.CallTo(() => reader.GetSummaryAsync(MetricsPeriod.AllTime, A<CancellationToken>._))
            .Returns(new MetricsSummary(MetricsPeriod.AllTime, 1, 0, 1, 2, 1, 0, 1, 1, 1));
        var cb = UiTestData.Callback("stats:all", userId: 10);

        var result = await handler.HandleAsync(cb);

        Assert.That(result, Is.Null);
        A.CallTo(() => reader.GetSummaryAsync(MetricsPeriod.AllTime, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
        A.CallTo(() => bot.EditTextAsync(cb.ChatId, cb.MessageId, A<string>.That.Contains("Всё время"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Test]
    public async Task TryHandleCommandAsync_CoversNonStatsNonAdminAndAdmin()
    {
        var handler = CreateHandler(out var reader, out var bot, 10L);
        A.CallTo(() => reader.GetSummaryAsync(MetricsPeriod.Last30Days, A<CancellationToken>._))
            .Returns(new MetricsSummary(MetricsPeriod.Last30Days, 2, 1, 1, 4, 2, 1, 1, 1, 1));

        var nonStats = await handler.TryHandleCommandAsync(UiTestData.Message("/start", userId: 10));
        var nonAdmin = await handler.TryHandleCommandAsync(UiTestData.Message("/stats 30", userId: 99));
        var admin = await handler.TryHandleCommandAsync(UiTestData.Message("/stats 30", userId: 10));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nonStats, Is.False);
            Assert.That(nonAdmin, Is.False);
            Assert.That(admin, Is.True);
        }

        A.CallTo(() => bot.SendTextAsync(100, A<string>.That.Contains("Последние 30 дней"), A<BotKeyboard>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }
}
