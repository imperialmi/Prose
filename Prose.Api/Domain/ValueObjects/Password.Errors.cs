using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Password
{
    public static class Errors
    {
        public static readonly Error Empty = Error.Validation(
            code: "Password.Empty",
            description: "Password cannot be empty.");

        public static readonly Error MinLength = Error.Validation(
            code: "Password.MinLength",
            description: $"Password must be at least {Password.MinLength} characters.");

        public static readonly Error MaxByteCount = Error.Validation(
            code: "Password.MaxByteCount",
            description: $"Password must be at most {Password.MaxByteCount} bytes.");

        public static readonly Error WhiteSpace = Error.Validation(
            code: "Password.WhiteSpace",
            description: "Password must not contain white space.");
    }
}
