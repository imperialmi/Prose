using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Title
{
    public static class Errors
    {
        public static readonly Error Empty = Error.Validation(
            code: "Title.Empty",
            description: "Title cannot be empty.");

        public static readonly Error MaxLength = Error.Validation(
            code: "Title.MaxLength",
            description: $"Title must be at most {Title.MaxLength} characters.");
    }
}
