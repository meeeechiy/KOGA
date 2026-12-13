using Domain.Errors;
using Domain.helpers;

namespace Domain.ValueObjects;

public record PeopleCount
{
    public int Value { get; }
    public const int MinValue = 2;
    public const int MaxValue = 30;
    private PeopleCount(int value)
    {
        Value = value;
    }

    public static Result<PeopleCount> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<PeopleCount>.Fail(EventErrors.InvalidPeopleCount);
        }

        var text = raw.Trim();

        if (!text.All(char.IsAsciiDigit) || !int.TryParse(text, out var count) || count < MinValue || count > MaxValue)
        {
            return Result<PeopleCount>.Fail(EventErrors.InvalidPeopleCount);
        }

        return Result<PeopleCount>.Ok(new PeopleCount(count));
    }

    public override string? ToString()
    {
        return Value.ToString();
    }
}