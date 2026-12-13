using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class DateStep : WizardStep<EventDate?>
{
    public override int Order => 3;
    public override WizardStepKey Key => WizardStepKey.Date;
    public override WizardInputKind InputKind => WizardInputKind.Text;
    public override bool IsSkippable => true;

    public override Result<EventDate?> Parse(WizardInput input) =>
        input switch
        {
            WizardInput.Skip => Result<EventDate?>.Ok(null),
            WizardInput.Text(var text) => EventDate.Create(text).Map<EventDate?>(x => x),
            _ => Result<EventDate?>.Fail(EventErrors.InvalidDate)
        };

    protected override void ApplyToDraft(WizardDraft d, EventDate? v) => d.SetDate(v);
    protected override Result ApplyToEvent(Event e, EventDate? v) => e.ChangeDate(v);
}