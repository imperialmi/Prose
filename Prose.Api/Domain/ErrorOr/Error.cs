namespace Prose.Api.Domain.ErrorOr;

internal readonly partial record struct Error
{
    public string Code { get; }

    public string Description { get; }

    public ErrorType Type { get; }

    private Error(string code, string description, ErrorType type)
    {
        Code = code;
        Description = description;
        Type = type;
    }

    public static Error Failure(
        string code = "Failure",
        string description = "A 'Failure' error has occurred.") =>
        new(code, description, ErrorType.Failure);

    public static Error Unexpected(
        string code = "Unexpected",
        string description = "A 'Unexpected' error has occurred.") =>
        new(code, description, ErrorType.Unexpected);

    public static Error Validation(
        string code = "Validation",
        string description = "A 'Validation' error has occurred.") =>
        new(code, description, ErrorType.Validation);

    public static Error Conflict(
        string code = "Conflict",
        string description = "A 'Conflict' error has occurred.") =>
        new(code, description, ErrorType.Conflict);

    public static Error NotFound(
        string code = "NotFound",
        string description = "A 'Not Found' error has occurred.") =>
        new(code, description, ErrorType.NotFound);

    public static Error Unauthorized(
        string code = "Unauthorized",
        string description = "A 'Unauthorized' error has occurred.") =>
        new(code, description, ErrorType.Unauthorized);

    public static Error Forbidden(
        string code = "Forbidden",
        string description = "A 'Forbidden' error has occurred.") =>
        new(code, description, ErrorType.Forbidden);
}
