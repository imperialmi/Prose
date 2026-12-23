using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.Timestamps;

namespace Prose.Api.Domain.Entities;

internal sealed partial class RefreshToken :
    Entity<RefreshToken>, ICreatedAt
{
    public Id<TokenFamily> TokenFamilyId { get; }
    public string TokenHash { get; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    public DateTimeOffset? ConsumedAt { get; private set; }

    public bool IsConsumed() => ConsumedAt.HasValue;

    public void Consume(DateTimeOffset now)
    {
        ConsumedAt ??= now;
    }

    public DateTimeOffset CreatedAt { get; private set; }
    DateTimeOffset ICreatedAt.Value
    {
        get => CreatedAt;
        set => CreatedAt = value;
    }

    public TokenFamily TokenFamily { get; } = null!;

    public uint RowVersion { get; }

    private RefreshToken(Id<RefreshToken> id) : base(id)
    {
        TokenHash = default!;
    }

    private RefreshToken(
        Id<RefreshToken> id,
        Id<TokenFamily> tokenFamilyId,
        string tokenHash,
        DateTimeOffset expiresAt
    ) : base(id)
    {
        TokenFamilyId = tokenFamilyId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public static ErrorOr<RefreshToken> Create(
        Id<RefreshToken> id,
        Id<TokenFamily> tokenFamilyId,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset now
    )
    {
        if (expiresAt <= now)
        {
            return Errors.Expired;
        }
        return new RefreshToken(
            id,
            tokenFamilyId,
            tokenHash,
            expiresAt);
    }

    public ErrorOr<RefreshToken> Rotate(
        Id<RefreshToken> id,
        TokenFamily tokenFamily,
        string tokenHash,
        DateTimeOffset expiresAt,
        DateTimeOffset now)
    {
        if (TokenFamilyId != tokenFamily.Id)
        {
            return Errors.Invalid;
        }
        if (tokenFamily.IsRevoked())
        {
            return Errors.Revoked;
        }
        if (IsConsumed())
        {
            return Errors.Consumed;
        }
        if (IsExpired(now))
        {
            return Errors.Expired;
        }
        var refreshToken = Create(
            id,
            TokenFamilyId,
            tokenHash,
            expiresAt,
            now);

        if (refreshToken.IsError)
        {
            return refreshToken.Errors;
        }
        Consume(now);

        return refreshToken.Unwrap();
    }
}
