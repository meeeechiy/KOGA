using Domain.Entities;

namespace Application.Services;

public abstract record FeedState
{
    private FeedState() { }

    public sealed record Expired : FeedState;
    public sealed record Empty(bool CanUndo) : FeedState;
    public sealed record Card(Event Event, bool CanUndo) : FeedState;
}