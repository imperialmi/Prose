using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Title : ValueObject<string>
{
    public const int MaxLength = 256;

    private Title(string value) : base(value) { }

    public static ErrorOr<Title> Create(string? value)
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
        return new Title(value);
    }
}
