using Koga.Bot.Application;

namespace Koga.Bot.Presentation;

public class BotStateMachine(IStateStore states)
{
    public BotState GetState(long userId) => states.GetOrCreate(userId).CurrentState;

    public void TransitionTo(long userId, BotState next)
    {
        var session = states.GetOrCreate(userId);
        var prev = session.CurrentState;
        if (prev == next) return;

        if (prev == BotState.Wizard)
            session.Wizard = null;

        if (next == BotState.MainMenu)
            states.ClearAll(userId);

        session.CurrentState = next;
    }
}