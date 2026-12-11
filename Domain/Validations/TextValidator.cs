using Domain.helpers;

namespace Domain.Validations;

internal static class TextValidator
{
    public static Result<string> Validate(string? raw, int minLength, int maxLength, Error error)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length < minLength || raw.Length > maxLength)
        {
            return Result<string>.Fail(error);
        }
        var trimmed = raw.Trim();
        if (trimmed.Length < minLength || trimmed.Length > maxLength)
        {
            return Result<string>.Fail(error);
        }
        return Result<string>.Ok(trimmed);
    }
}