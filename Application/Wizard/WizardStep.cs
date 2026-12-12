using Domain.Entities;
using Domain.helpers;

namespace Application.Wizard;

public abstract class WizardStep<T> : IWizardStep
{
    public abstract int Order { get; }
    public abstract WizardStepKey Key { get; }
    public abstract WizardInputKind InputKind { get; }
    public virtual bool IsSkippable => false;

    public abstract Result<T> Parse(WizardInput input);
    protected abstract void ApplyToDraft(WizardDraft draft, T value);
    protected abstract void ApplyToEvent(Event ev, T value);

    public Result ApplyToDraft(WizardDraft draft, WizardInput input)
    {
        var parsed = Parse(input);
        if (parsed.IsFailure) return Result.Fail(parsed.Error);
        ApplyToDraft(draft, parsed.Value);
        return Result.Ok();
    }

    public Result ApplyToEvent(Event ev, WizardInput input)
    {
        var parsed = Parse(input);
        if (parsed.IsFailure) return Result.Fail(parsed.Error);
        ApplyToEvent(ev, parsed.Value);
        return Result.Ok();
    }
}