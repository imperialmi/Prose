namespace Prose.Api.Domain.ErrorOr;

internal partial interface IErrorOr<out TValue>
{
    TNextValue Match<TNextValue>(Func<TValue, TNextValue> onValue, Func<IReadOnlyList<Error>, TNextValue> onError);
}

internal readonly partial union ErrorOr<TValue>
{
    public TNextValue Match<TNextValue>(Func<TValue, TNextValue> onValue, Func<IReadOnlyList<Error>, TNextValue> onError) => this switch
    {
        TValue value => onValue(value),
        IReadOnlyList<Error> errors => onError(errors),
    };
}
