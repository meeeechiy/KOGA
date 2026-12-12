using Domain.Entities;
using Domain.helpers;

namespace Application.Wizard;

public abstract record WizardOutcome
{
    public sealed record NextStep(IWizardStep Step) : WizardOutcome;

    public sealed record Created : WizardOutcome;

    public sealed record Updated(Event Event) : WizardOutcome;

    public sealed record ValidationFailed(Error Error) : WizardOutcome;

    public sealed record NotFound : WizardOutcome;

    public sealed record Inactive : WizardOutcome;
}