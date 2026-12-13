using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class TitleStep : WizardStep<EventTitle>
{
    public override int Order => 1;
    public override WizardStepKey Key => WizardStepKey.Title;
    public override WizardInputKind InputKind => WizardInputKind.Text;
    public override Result<EventTitle> Parse(WizardInput input) =>
        input is WizardInput.Text(var text)
            ? EventTitle.Create(text)
            : Result<EventTitle>.Fail(EventErrors.InvalidTitle);
    protected override void ApplyToDraft(WizardDraft d, EventTitle v) => d.SetTitle(v);
    protected override Result ApplyToEvent(Event e, EventTitle v) => e.ChangeTitle(v);
}