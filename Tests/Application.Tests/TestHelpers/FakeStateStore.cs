using Application.Sessions;

namespace Application.Tests.TestHelpers;

internal sealed class FakeStateStore : IStateStore
{
    private readonly Dictionary<long, UserSession> _sessions = new();

    public UserSession GetOrCreate(long userId)
    {
        if (!_sessions.TryGetValue(userId, out var session))
        {
            session = new UserSession();
            _sessions[userId] = session;
        }

        return session;
    }

    public void ClearAll(long userId)
    {
        if (_sessions.TryGetValue(userId, out var session))
            session.ClearAll();
    }
}
