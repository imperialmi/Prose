namespace Prose.Api.Domain.ErrorOr;

internal interface IErrorOr
{
    bool IsSuccess { get; }

    bool IsError { get; }

    IReadOnlyList<Error> Errors { get; }
}

internal partial interface IErrorOr<out TValue> : IErrorOr
    where TValue : notnull;

internal readonly partial union ErrorOr<TValue>(
    TValue,
    IReadOnlyList<Error>
) : IErrorOr<TValue>
    where TValue : notnull
{
    public bool IsSuccess => this is TValue;

    public bool IsError => this is IReadOnlyList<Error>;

    public IReadOnlyList<Error> Errors => this switch
    {
        IReadOnlyList<Error> errors => errors,
        TValue => throw new InvalidOperationException(
            "Cannot access the errors when outcome is success.")
    };

    public static implicit operator ErrorOr<TValue>(Error error) => new([error]);

    public static implicit operator ErrorOr<TValue>(Error[] errors) => new(errors);

    public static implicit operator ErrorOr<TValue>(List<Error> errors) => new(errors);

    public static implicit operator TValue(ErrorOr<TValue> errorOr) => errorOr switch
    {
        TValue value => value,
        IReadOnlyList<Error> => throw new InvalidOperationException(
            "Cannot access the value when outcome is error.")
    };
}
