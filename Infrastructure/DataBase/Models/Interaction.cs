namespace Infrastructure.Models;

public interface IInteraction
{
    public long UserId { get; set; }
    public long EventId { get; set; }
}