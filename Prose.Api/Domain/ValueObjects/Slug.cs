using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Text.RegularExpressions;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Slug : ValueObject<string>
{
    public const int MinLength = 2;
    public const int MaxLength = 128;

    private const string Letters = "a-zA-Z";
    private const string Digits = "0-9";
    private const string Separators = "-_";

    [GeneratedRegex($@"^[{Letters}{Digits}{Separators}]+\z")]
    private static partial Regex SupportedCharactersRegex { get; }

    [GeneratedRegex($@"[{Separators}]{{2,}}")]
    private static partial Regex ConsecutiveSeparatorsRegex { get; }

    [GeneratedRegex($@"^[{Letters}{Digits}]")]
    private static partial Regex StartsWithLetterOrDigitRegex { get; }

    [GeneratedRegex($@"[{Letters}{Digits}]\z")]
    private static partial Regex EndsWithLetterOrDigitRegex { get; }

    private Slug(string value) : base(value) { }

    public static ErrorOr<Slug> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Errors.Empty;
        }
        value = value.Trim();

        var errors = new List<Error>();

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            errors.Add(Errors.InvalidLength);
        }
        if (!SupportedCharactersRegex.IsMatch(value))
        {
            errors.Add(Errors.UnsupportedCharacters);
        }
        if (ConsecutiveSeparatorsRegex.IsMatch(value))
        {
            errors.Add(Errors.ConsecutiveSeparators);
        }
        if (!StartsWithLetterOrDigitRegex.IsMatch(value))
        {
            errors.Add(Errors.DoesNotStartWithLetterOrDigit);
        }
        if (!EndsWithLetterOrDigitRegex.IsMatch(value))
        {
            errors.Add(Errors.DoesNotEndWithLetterOrDigit);
        }
        if (errors.Count > 0) return errors;

        return new Slug(value.ToLowerInvariant());
    }
}
