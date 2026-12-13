using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class DescriptionStep : WizardStep<EventDescription>
{
    public override int Order => 5;
    public override WizardStepKey Key => WizardStepKey.Description;
    public override WizardInputKind InputKind => WizardInputKind.Text;

    public override Result<EventDescription> Parse(WizardInput input) =>
        input is WizardInput.Text(var text)
            ? EventDescription.Create(text)
            : Result<EventDescription>.Fail(EventErrors.InvalidDescription);
    protected override void ApplyToDraft(WizardDraft d, EventDescription v) => d.SetDescription(v);
    protected override Result ApplyToEvent(Event e, EventDescription v) => e.ChangeDescription(v);
}