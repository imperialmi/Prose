using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Text.Json;

namespace Prose.Api.Domain.ValueObjects;

internal sealed partial record Body : ValueObject<JsonElement>
{
    private Body(JsonElement value) : base(value) { }

    public static ErrorOr<Body> Create(JsonElement value)
    {
        if (value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return Errors.Empty;
        }
        if (value.ValueKind is not JsonValueKind.Object)
        {
            return Errors.Unsupported;
        }
        return new Body(value.Clone());
    }
}
