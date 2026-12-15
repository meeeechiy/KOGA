using Infrastructure;

namespace UI;

public interface ICallbackHandler
{
    bool CanHandle(string data);
    Task<BotState?> HandleAsync(IncomingCallback cb, CancellationToken ct = default);
}
