namespace Application.Wizard;

public abstract record WizardInput
{
    public sealed record Text(string? Value) : WizardInput;

    public sealed record Photo(string? FileId) : WizardInput;

    public sealed record Choice(int CategoryIndex) : WizardInput;

    public sealed record Skip : WizardInput;
}