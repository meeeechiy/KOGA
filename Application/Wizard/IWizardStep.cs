using Domain.Entities;
using Domain.helpers;

namespace Application.Wizard;

public interface IWizardStep
{
    int Order { get; }
    WizardStepKey Key { get; }
    WizardInputKind InputKind { get; }
    bool IsSkippable { get; }
    Result ApplyToDraft(WizardDraft draft, WizardInput input);
    Result ApplyToEvent(Event ev, WizardInput input);
}