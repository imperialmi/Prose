using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Body
{
    public static class Errors
    {
        public static readonly Error Empty = Error.Validation(
            code: "Body.Empty",
            description: "Body cannot be empty.");

        public static readonly Error Unsupported = Error.Validation(
            code: "Body.Unsupported",
            description: "Body must be a JSON object.");
    }
}
