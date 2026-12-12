using System.Net.Sockets;
using Application;
using Application.Repositories;
using Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Npgsql;
using Telegram.Bot;
using UI;
using Microsoft.EntityFrameworkCore;

var token = Environment.GetEnvironmentVariable("BOT_TOKEN");
if (string.IsNullOrWhiteSpace(token))
{
    Console.Error.WriteLine("Задай токен бота: set BOT_TOKEN=... (получить у @BotFather)");
    return 1;
}

var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = "Host=localhost;Port=5432;Database=koga;Username=postgres;Password=Capslock";

var builder = Host.CreateApplicationBuilder(args);

// Явное управление зависимостями по слоям
builder.Services.Configure<BotOptions>(o => { o.Token = token; });

// Infrastructure
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<KogaDbContext>(options => { options.UseNpgsql(connectionString); });
builder.Services.AddSingleton<IDatabaseInitializer, PostgresDatabaseInitializer>();
builder.Services.AddHostedService<DailyNotificationService>();
builder.Services.AddSingleton<IStateStore, InMemoryStateStore>();
builder.Services.AddScoped<IEventRepository, PostgresEventRepository>();
builder.Services.AddScoped<IInteractionRepository, PostgresInteractionRepository>();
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
builder.Services.AddHostedService<TelegramBotHostedService>();
builder.Services.AddScoped<IUserRepository, PostgresUserRepository>();
builder.Services.AddHostedService<DailyNotificationService>();

// Application
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<DiscoveryService>();
builder.Services.AddSingleton<IWizardStep, TitleStep>();
builder.Services.AddSingleton<IWizardStep, CategoryStep>();
builder.Services.AddSingleton<IWizardStep, DateStep>();
builder.Services.AddSingleton<IWizardStep, PhotoStep>();
builder.Services.AddSingleton<IWizardStep, DescriptionStep>();
builder.Services.AddSingleton<IWizardStep, PeopleStep>();
builder.Services.AddSingleton<IWizardStep, GroupStep>();
builder.Services.AddScoped<WizardEngine>();

// Presentation
builder.Services.AddScoped<ScreenHelper>();
builder.Services.AddScoped<ICallbackHandler, MenuHandler>();
builder.Services.AddScoped<ICallbackHandler, MyEventsHandler>();
builder.Services.AddScoped<WizardHandler>();
builder.Services.AddScoped<ICallbackHandler>(sp => sp.GetRequiredService<WizardHandler>());
builder.Services.AddScoped<ICallbackHandler, DiscoveryHandler>();
builder.Services.AddScoped<BotDispatcher>();

await builder.Build().RunAsync();
return 0;