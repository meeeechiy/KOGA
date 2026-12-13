using Domain.Entities;
using Domain.helpers;

namespace Application.Wizard.WizardSteps;

public sealed class PhotoStep : WizardStep<string?>
{
    public override int Order => 4;
    public override WizardStepKey Key => WizardStepKey.Photo;
    public override WizardInputKind InputKind => WizardInputKind.Photo;
    public override bool IsSkippable => true;

    public override Result<string?> Parse(WizardInput input) =>
        input switch
        {
            WizardInput.Skip => Result<string?>.Ok(null),
            WizardInput.Photo(var id) when !string.IsNullOrWhiteSpace(id) => Result<string?>.Ok(id),
            _ => Result<string?>.Fail(WizardErrors.PhotoRequired)
        };

    protected override void ApplyToDraft(WizardDraft d, string? v) => d.SetPhoto(v);
    protected override Result ApplyToEvent(Event e, string? v)
    {
        e.ChangePhotoFileId(v);
        return Result.Ok();
    }
}