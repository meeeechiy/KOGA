using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class PeopleStep : WizardStep<PeopleCount>
{
    public override int Order => 6;
    public override WizardStepKey Key => WizardStepKey.People;
    public override WizardInputKind InputKind => WizardInputKind.Text;

    public override Result<PeopleCount> Parse(WizardInput input) =>
        input is WizardInput.Text(var text)
            ? PeopleCount.Create(text)
            : Result<PeopleCount>.Fail(EventErrors.InvalidPeopleCount);    protected override void ApplyToDraft(WizardDraft d, PeopleCount v) => d.SetPeople(v);
    protected override Result ApplyToEvent(Event e, PeopleCount v) => e.ChangePeopleCount(v);
}