using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Email
{
    public static class Errors
    {
        public static readonly Error Empty = Error.Validation(
            code: "Email.Empty",
            description: "Email address cannot be empty.");

        public static readonly Error MaxLength = Error.Validation(
            code: "Email.MaxLength",
            description: $"Email address must be at most {Email.MaxLength} characters.");

        public static readonly Error IncorrectFormat = Error.Validation(
            code: "Email.IncorrectFormat",
            description: "Email address uses an incorrect format.");
    }
}
