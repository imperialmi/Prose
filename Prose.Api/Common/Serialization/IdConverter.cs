using Prose.Api.Domain.Primitives;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Prose.Api.Common.Serialization;

internal sealed class IdConverter<TEntity> : JsonConverter<Id<TEntity>>
    where TEntity : IEntity<TEntity>
{
    public override Id<TEntity> Read(
        ref Utf8JsonReader reader,
        Type typeToConvert,
        JsonSerializerOptions options) =>
        Id<TEntity>.From(reader.GetGuid());

    public override void Write(
        Utf8JsonWriter writer,
        Id<TEntity> id,
        JsonSerializerOptions options) =>
        writer.WriteStringValue(id.Value);
}
