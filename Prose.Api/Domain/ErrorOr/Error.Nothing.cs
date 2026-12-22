namespace Prose.Api.Domain.ErrorOr;

internal readonly record struct Nothing;

internal readonly partial record struct Error
{
    public static Nothing Nothing => default;
}
