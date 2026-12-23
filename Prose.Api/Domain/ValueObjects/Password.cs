using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Text;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Password : ValueObject<string>
{
    public const int MinLength = 8;
    public const int MaxByteCount = 72;

    private Password(string value) : base(value) { }

    public static ErrorOr<Password> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Errors.Empty;
        }
        var errors = new List<Error>();

        if (value.Length < MinLength)
        {
            errors.Add(Errors.MinLength);
        }
        if (Encoding.UTF8.GetByteCount(value) > MaxByteCount)
        {
            errors.Add(Errors.MaxByteCount);
        }
        if (value.Any(char.IsWhiteSpace))
        {
            errors.Add(Errors.WhiteSpace);
        }
        if (errors.Count > 0) return errors;

        return new Password(value);
    }
}
