namespace Infrastructure.Models;

public class Favorite: IInteraction
{
    public long UserId { get; set; }
    public long EventId { get; set; }

    public Favorite(long userId, long eventId)
    {
        UserId = userId;
        EventId = eventId;
    }
}
// TODO: мб в домен перекинуть