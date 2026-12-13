using System.Text.RegularExpressions;
using Domain.Errors;
using Domain.helpers;

namespace Domain.ValueObjects;

public record GroupLink
{
    public string Value { get; }

    private static readonly Regex LinkRegex = new(@"^https://(t\.me|telegram\.me)/[a-zA-Z0-9_+/-]+(\?.*)?$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private GroupLink(string value)
    {
        Value = value;
    }

    public static Result<GroupLink> Create(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            return Result<GroupLink>.Fail(EventErrors.InvalidGroupLink);
        }
        var trimmed = raw.Trim();
        var check = LinkRegex.IsMatch(trimmed);
        if (!check)
        {
            return Result<GroupLink>.Fail(EventErrors.InvalidGroupLink);
        }
        return Result<GroupLink>.Ok(new GroupLink(trimmed));
    }

    public override string ToString() => Value;
}