namespace Prose.Api.Domain.ErrorOr;

internal partial interface IErrorOr<out TValue> : IErrorOr
{
    TValue Unwrap();
}

internal readonly partial union ErrorOr<TValue>
{
    public TValue Unwrap() => this switch
    {
        TValue value => value,
        IReadOnlyList<Error> => throw new InvalidOperationException(
            "Cannot unwrap the value when outcome is error.")
    };
}
