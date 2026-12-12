using Application.Wizard;

namespace Application.Sessions;

public sealed class UserSession
{
    public WizardSession? Wizard { get; private set; }
    public CategorySelection Categories { get; } = new();
    public FeedCursor? Feed { get; private set; }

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