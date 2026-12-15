using System.Net.Sockets;
using Application.Metrics;
using Application.Repositories;
using Application.Services;
using Application.Sessions;
using Application.Wizard;
using Application.Wizard.WizardSteps;
using Infrastructure;
using Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Telegram.Bot;
using UI;

var token = Environment.GetEnvironmentVariable("BOT_TOKEN");
if (string.IsNullOrWhiteSpace(token))
{
    Console.Error.WriteLine("Задай токен бота: set BOT_TOKEN=... (получить у @BotFather)");
    return 1;
}

var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = "Host=localhost;Port=5432;Database=koga;Username=postgres;Password=Capslock";

var adminIds = AdminOptions.ParseIds(Environment.GetEnvironmentVariable("ADMIN_IDS"));

var builder = Host.CreateApplicationBuilder(args);

// Явное управление зависимостями по слоям
builder.Services.Configure<BotOptions>(o => { o.Token = token; });
builder.Services.Configure<NotificationOptions>(_ => { });
builder.Services.Configure<AdminOptions>(o =>
{
    foreach (var id in adminIds)
        o.AdminIds.Add(id);
});

// Infrastructure
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContextFactory<KogaDbContext>(options => { options.UseNpgsql(connectionString); });
builder.Services.AddSingleton<IDatabaseInitializer, PostgresDatabaseInitializer>();
builder.Services.AddSingleton<IStateStore, InMemoryStateStore>();
builder.Services.AddSingleton<IEventRepository, EventRepository>();
builder.Services.AddSingleton<IInteractionRepository, InteractionRepository>();
builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IMetricsTracker, EfMetricsTracker>();
builder.Services.AddSingleton<IMetricsReader, EfMetricsReader>();
builder.Services.AddSingleton<ITelegramBotClient>(sp =>
{
    var opts = sp.GetRequiredService<IOptions<BotOptions>>().Value;
    var handler = new SocketsHttpHandler();
    handler.UseProxy = false;
    handler.ConnectCallback = async (ctx, ct) =>
    {
        var s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await s.ConnectAsync(ctx.DnsEndPoint, ct);
            return new NetworkStream(s, ownsSocket: true);
        }
        catch
        {
            s.Dispose();
            throw;
        }
    };
    return new TelegramBotClient(opts.Token, new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) });
});
builder.Services.AddSingleton<IBotPort, TelegramBotPort>();
builder.Services.AddSingleton<DailyNotificationSender>();
builder.Services.AddHostedService<TelegramBotHostedService>();
builder.Services.AddHostedService<DailyNotificationService>();

// Application
builder.Services.AddSingleton<EventService>();
builder.Services.AddSingleton<FeedService>();
builder.Services.AddSingleton<FavoritesService>();
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddSingleton<IWizardStep, TitleStep>();
builder.Services.AddSingleton<IWizardStep, CategoryStep>();
builder.Services.AddSingleton<IWizardStep, DateStep>();
builder.Services.AddSingleton<IWizardStep, PhotoStep>();
builder.Services.AddSingleton<IWizardStep, DescriptionStep>();
builder.Services.AddSingleton<IWizardStep, PeopleStep>();
builder.Services.AddSingleton<IWizardStep, GroupStep>();
builder.Services.AddSingleton<WizardEngine>();

// Presentation
builder.Services.AddSingleton<ScreenHelper>();
builder.Services.AddSingleton<ICallbackHandler, MenuHandler>();
builder.Services.AddSingleton<ICallbackHandler, MyEventsHandler>();
builder.Services.AddSingleton<WizardHandler>();
builder.Services.AddSingleton<ICallbackHandler>(sp => sp.GetRequiredService<WizardHandler>());
builder.Services.AddSingleton<ICallbackHandler, DiscoveryHandler>();
builder.Services.AddSingleton<StatsHandler>();
builder.Services.AddSingleton<ICallbackHandler>(sp => sp.GetRequiredService<StatsHandler>());
builder.Services.AddSingleton<BotDispatcher>();

await builder.Build().RunAsync();
return 0;
