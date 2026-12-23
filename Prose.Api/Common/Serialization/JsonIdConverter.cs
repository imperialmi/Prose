using Prose.Api.Domain.Primitives;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Prose.Api.Common.Serialization;

internal sealed class JsonIdConverter : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert is { IsGenericType: true } &&
        typeToConvert.GetGenericTypeDefinition() == typeof(Id<>);

    public override JsonConverter? CreateConverter(
        Type typeToConvert,
        JsonSerializerOptions options) =>
        (JsonConverter?) Activator.CreateInstance(
            typeof(IdConverter<>).MakeGenericType(
                typeToConvert.GetGenericArguments()[0]));
}
