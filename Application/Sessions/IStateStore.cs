namespace Application.Sessions;


public interface IStateStore
{
    UserSession GetOrCreate(long userId);
    void ClearAll(long userId);
}