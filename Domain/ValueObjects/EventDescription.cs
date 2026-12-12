using Domain.Errors;
using Domain.helpers;
using Domain.Validations;

namespace Domain.ValueObjects;

public record EventDescription
{
    public string Value { get; }
    public const int MinLength = 1;
    public const int MaxLength = 600;

    private EventDescription(string value)
    {
        Value = value;
    }

    public static Result<EventDescription> Create(string? raw)
    {
        return TextValidator.Validate(raw,  MinLength, MaxLength, EventErrors.InvalidDescription).Map(value => new EventDescription(value));
    }

    public override string ToString()
    {
        return Value;
    }
}