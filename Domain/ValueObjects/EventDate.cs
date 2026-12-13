using System.Globalization;
using Domain.Errors;
using Domain.helpers;

namespace Domain.ValueObjects;

public record EventDate
{
    public DateOnly Value { get; }

    private static readonly string[] DateFormats =
    [
        "dd.MM.yyyy",
        "yyyy-MM-dd",
        "dd.MM.yy"
    ];

    private EventDate(DateOnly value)
    {
        Value = value;
    }

    public static Result<EventDate> Create(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result<EventDate>.Fail(EventErrors.InvalidDate);
        }

        var text = raw.Trim();

        if (!DateOnly.TryParseExact(
                text,
                DateFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return Result<EventDate>.Fail(EventErrors.InvalidDate);
        }

        var eventDate = new EventDate(date);

        if (eventDate.IsPast())
        {
            return Result<EventDate>.Fail(EventErrors.DateInPast);
        }

        return Result<EventDate>.Ok(eventDate);
    }
    public static EventDate Restore(DateOnly date)
    {
        return new EventDate(date);
    }

    public bool IsPast()
    {
        return Value < DateOnly.FromDateTime(DateTime.Now);
    }

    public override string ToString()
    {
        return Value.ToString("d MMMM yyyy", CultureInfo.GetCultureInfo("ru-RU"));
    }
}