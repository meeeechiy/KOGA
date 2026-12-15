using Koga.Bot.Application;

namespace Koga.Bot.Presentation;

public interface ICallbackHandler
{
    bool CanHandle(string data);
    Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default);
}