using Domain.Errors;
using Domain.helpers;
using Domain.Validations;

namespace Domain.ValueObjects;

public record EventTitle
{
    public string Value { get; }
    public const int MinLength = 1;
    public const int MaxLength = 65;

    private EventTitle(string value)
    {
        Value = value;
    }

    public static Result<EventTitle> Create(string? raw)
    {
        return TextValidator.Validate(raw,  MinLength, MaxLength, EventErrors.InvalidTitle).Map(value => new EventTitle(value));
    }

    public override string ToString()
    {
        return Value;
    }
}