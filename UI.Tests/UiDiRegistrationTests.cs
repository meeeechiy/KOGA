using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Application.Sessions;
using Application.Wizard;
using Application.Wizard.WizardSteps;
using FakeItEasy;
using Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using UI.Handlers.Discovery;
using UI.Handlers.MyEvents;
using UI.Handlers.Wizard;

namespace UI.Tests;

[TestFixture]
public sealed class UiDiRegistrationTests
{
    private static ServiceProvider BuildUiServiceProvider()
    {
        var services = new ServiceCollection();

        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton(TimeProvider.System);
        services.Configure<AdminOptions>(_ => { });

        services.AddSingleton(A.Fake<IStateStore>());
        services.AddSingleton(A.Fake<IEventRepository>());
        services.AddSingleton(A.Fake<IInteractionRepository>());
        services.AddSingleton(A.Fake<IUserRepository>());
        services.AddSingleton(A.Fake<IMetricsTracker>());
        services.AddSingleton(A.Fake<IMetricsReader>());
        services.AddSingleton(A.Fake<IBotPort>());

        services.AddSingleton<EventService>();
        services.AddSingleton<FeedService>();
        services.AddSingleton<FavoritesService>();
        services.AddSingleton<MetricsService>();
        services.AddSingleton<IWizardStep, TitleStep>();
        services.AddSingleton<IWizardStep, CategoryStep>();
        services.AddSingleton<IWizardStep, DateStep>();
        services.AddSingleton<IWizardStep, PhotoStep>();
        services.AddSingleton<IWizardStep, DescriptionStep>();
        services.AddSingleton<IWizardStep, PeopleStep>();
        services.AddSingleton<IWizardStep, GroupStep>();
        services.AddSingleton<WizardEngine>();

        services.AddSingleton<ScreenHelper>();
        services.AddSingleton<BotStateMachine>();
        services.AddSingleton<MyEventsView>();
        services.AddSingleton<WizardView>();
        services.AddSingleton<WizardMessageHandler>();
        services.AddSingleton<DiscoveryView>();
        services.AddSingleton<StatsHandler>();
        services.AddSingleton<ICallbackHandler>(sp => sp.GetRequiredService<StatsHandler>());

        var handlerTypes = typeof(ICallbackHandler).Assembly
            .GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false }
                        && typeof(ICallbackHandler).IsAssignableFrom(t)
                        && t != typeof(StatsHandler));

        foreach (var type in handlerTypes)
            services.AddSingleton(typeof(ICallbackHandler), type);

        services.AddSingleton<BotDispatcher>();

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true
        });
    }

    [Test]
    public void ServiceProvider_ResolvesBotDispatcherAndAllCallbackHandlers()
    {
        using var sp = BuildUiServiceProvider();

        var dispatcher = sp.GetRequiredService<BotDispatcher>();
        var handlers = sp.GetServices<ICallbackHandler>().ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dispatcher, Is.Not.Null);
            Assert.That(handlers, Has.Count.EqualTo(24));
        }
    }

    [TestCase("menu")]
    [TestCase("menu:notify")]
    [TestCase("notify:on")]
    [TestCase("notify:off")]
    [TestCase("manage")]
    [TestCase("my:1")]
    [TestCase("del:1")]
    [TestCase("delok:1")]
    [TestCase("new")]
    [TestCase("edit:1")]
    [TestCase("ef:1:title")]
    [TestCase("cancel")]
    [TestCase("skip")]
    [TestCase("ccat:0")]
    [TestCase("find")]
    [TestCase("cat:0")]
    [TestCase("go")]
    [TestCase("like")]
    [TestCase("dis")]
    [TestCase("next")]
    [TestCase("undo")]
    [TestCase("joinc")]
    [TestCase("favs")]
    [TestCase("fav:1")]
    [TestCase("join:1")]
    [TestCase("unfav:1")]
    [TestCase("stats:7")]
    public void CallbackRouting_HasExactlyOneHandlerPerCallbackPattern(string callbackData)
    {
        using var sp = BuildUiServiceProvider();
        var handlers = sp.GetServices<ICallbackHandler>().ToList();

        var matching = handlers.Where(h => h.CanHandle(callbackData)).ToList();

        Assert.That(matching, Has.Count.EqualTo(1), $"Unexpected handler count for '{callbackData}'");
    }
}
