namespace Infrastructure.Models;

public class Skip : IInteraction
{
    public long UserId { get; set; }
    public long EventId { get; set; }

    public Skip(long userId, long eventId)
    {
        UserId = userId;
        EventId = eventId;
    }
}
// TODO: мб в домен перекинуть