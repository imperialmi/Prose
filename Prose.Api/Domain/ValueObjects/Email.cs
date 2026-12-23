using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Text.RegularExpressions;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Email : ValueObject<string>
{
    public const int MaxLength = 254;

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailFormatRegex { get; }

    private Email(string value) : base(value) { }

    public static ErrorOr<Email> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Errors.Empty;
        }
        value = value.Trim();

        if (value.Length > MaxLength)
        {
            return Errors.MaxLength;
        }
        if (!EmailFormatRegex.IsMatch(value))
        {
            return Errors.IncorrectFormat;
        }
        return new Email(value.ToLowerInvariant());
    }
}
