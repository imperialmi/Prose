namespace Prose.Api.Domain.ErrorOr;

internal static class ErrorExtensions
{
    public static string ToDebugString(this Error error) =>
        $"{error.Code}: {error.Description}";

    public static string ToDebugString(this IEnumerable<Error> errors) =>
        string.Join(Environment.NewLine, errors.Select(ToDebugString));
}
