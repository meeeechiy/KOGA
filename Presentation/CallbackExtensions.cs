using Koga.Bot.Application;

namespace Koga.Bot.Presentation;

internal static class CallbackExtensions
{
    public static bool TryParseId(this IncomingCallback cb, string prefix, out long id)
    {
        id = 0;
        return cb.Data.StartsWith(prefix) && long.TryParse(cb.Data.AsSpan(prefix.Length), out id);
    }

    public static bool TryParseInt(this IncomingCallback cb, string prefix, out int value)
    {
        value = 0;
        return cb.Data.StartsWith(prefix) && int.TryParse(cb.Data.AsSpan(prefix.Length), out value);
    }
}