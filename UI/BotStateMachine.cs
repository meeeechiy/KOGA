using System.Collections.Concurrent;
using Application.Sessions;

namespace UI;

public sealed class BotStateMachine(IStateStore states)
{
    private readonly ConcurrentDictionary<long, BotState> _userStates = new();

    public BotState GetState(long userId) =>
        _userStates.GetValueOrDefault(userId, BotState.MainMenu);

    public void TransitionTo(long userId, BotState next)
    {
        var prev = GetState(userId);
        if (prev == next) return;

        if (prev == BotState.Wizard)
            states.GetOrCreate(userId).ClearWizard();

        if (next == BotState.MainMenu)
            states.ClearAll(userId);

        _userStates[userId] = next;
    }

    public void Reset(long userId)
    {
        states.ClearAll(userId);
        _userStates[userId] = BotState.MainMenu;
    }
}
