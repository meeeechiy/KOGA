using Domain.Entities;
using Domain.Errors;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class GroupStep : WizardStep<GroupLink>
{
    public override int Order => 7;
    public override WizardStepKey Key => WizardStepKey.Group;
    public override WizardInputKind InputKind => WizardInputKind.Text;

    public override Result<GroupLink> Parse(WizardInput input) =>
        input is WizardInput.Text(var text)
            ? GroupLink.Create(text)
            : Result<GroupLink>.Fail(EventErrors.InvalidGroupLink);    protected override void ApplyToDraft(WizardDraft d, GroupLink v) => d.SetGroupLink(v);
    protected override Result ApplyToEvent(Event e, GroupLink v) => e.ChangeGroupLink(v);
}