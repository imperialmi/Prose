using Prose.Api.Common.Serialization;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Buffers.Text;
using System.Text.Json;

namespace Prose.Api.Common.Pagination;

internal static class CursorCodec
{
    private static readonly JsonSerializerOptions options = new()
    {
        Converters = { new JsonIdConverter() }
    };

    public static string Encode<TValue, TEntity>(TValue value, Id<TEntity> id)
        where TValue : notnull
        where TEntity : IEntity<TEntity> =>
        Base64Url.EncodeToString(
            JsonSerializer.SerializeToUtf8Bytes(
                new CursorKey<TValue, TEntity>(value, id),
                options));

    public static ErrorOr<CursorKey<TValue, TEntity>> Decode<TValue, TEntity>(string cursor)
        where TValue : notnull
        where TEntity : IEntity<TEntity>
    {
        try
        {
            var result = JsonSerializer.Deserialize<CursorKey<TValue, TEntity>?>(
                Base64Url.DecodeFromChars(cursor),
                options);

            if (result is not CursorKey<TValue, TEntity> key)
            {
                return CursorErrors.Empty;
            }
            return key;
        }
        catch (Exception ex) when (ex is FormatException or JsonException or NotSupportedException)
        {
            return CursorErrors.Undecodable;
        }
    }
}
