namespace Application.Wizard;

public abstract class WizardSession(WizardStepKey step)
{
    public WizardStepKey Step { get; protected set; } = step;
}

public sealed class CreateWizardSession(WizardStepKey firstStep) : WizardSession(firstStep)
{
    public WizardDraft Draft { get; } = new();

    public void MoveTo(WizardStepKey nextStep) => Step = nextStep;
}

public sealed class EditWizardSession(long eventId, WizardStepKey step) : WizardSession(step)
{
    public long EventId { get; } = eventId;
}