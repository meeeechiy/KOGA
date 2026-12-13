using Application.Wizard;

namespace Application.Sessions;

public sealed class UserSession
{
    private DateOnly? _lastActivityMoscowDate;

    public WizardSession? Wizard { get; private set; }
    public CategorySelection Categories { get; } = new();
    public FeedCursor? Feed { get; private set; }

    public bool TryMarkActivityForDay(DateOnly moscowDate)
    {
        if (_lastActivityMoscowDate == moscowDate)
            return false;

        _lastActivityMoscowDate = moscowDate;
        return true;
    }

    public void StartWizard(WizardSession wizard)
    {
        ArgumentNullException.ThrowIfNull(wizard);
        Wizard = wizard;
    }

    public void ClearWizard() => Wizard = null;

    public void StartFeed(IEnumerable<long> ids) => Feed = new FeedCursor(ids);

    public void ClearAll()
    {
        Wizard = null;
        Categories.Clear();
        Feed = null;
    }
}