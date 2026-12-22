namespace Prose.Api.Domain.Primitives;

internal interface IValueObject;

internal interface IValueObject<TValue> : IValueObject
    where TValue : notnull
{
    TValue Value { get; }
}

internal abstract record ValueObject<TValue> : IValueObject<TValue>
    where TValue : notnull
{
    public TValue Value { get; }

    protected ValueObject(TValue value)
    {
        Value = value;
    }

    public static implicit operator TValue(ValueObject<TValue> valueObject) =>
        valueObject.Value;

    public override string ToString() =>
        Value.ToString() ?? string.Empty;
}
