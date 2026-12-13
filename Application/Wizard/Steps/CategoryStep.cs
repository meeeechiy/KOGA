using Domain.Entities;
using Domain.helpers;
using Domain.ValueObjects;

namespace Application.Wizard.WizardSteps;

public sealed class CategoryStep : WizardStep<Category>
{
    public override int Order => 2;
    public override WizardStepKey Key => WizardStepKey.Category;
    public override WizardInputKind InputKind => WizardInputKind.Choice;

    public override Result<Category> Parse(WizardInput input) =>
        input is WizardInput.Choice(var idx)
            ? Category.FromIndex(idx)
            : Result<Category>.Fail(WizardErrors.CategoryRequired);

    protected override void ApplyToDraft(WizardDraft d, Category v) => d.SetCategory(v);
    protected override Result ApplyToEvent(Event e, Category v) => e.ChangeCategory(v);
}