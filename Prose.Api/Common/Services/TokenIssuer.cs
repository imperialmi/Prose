using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Prose.Api.Common.Options;
using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Prose.Api.Common.Services;

internal interface ITokenIssuer
{
    string IssueJsonWebToken(params Claim[] claims);

    string IssueOpaqueToken();
}

[Service<ITokenIssuer>(ServiceLifetime.Singleton)]
internal sealed class TokenIssuer(
    TimeProvider time,
    IOptions<JwtOptions> options
) : ITokenIssuer
{
    private readonly SigningCredentials signingCredentials = new(
        new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(options.Value.SigningKey)),
        options.Value.Algorithm);

    private readonly JsonWebTokenHandler handler = new()
    {
        SetDefaultTimesOnTokenCreation = false
    };

    public string IssueJsonWebToken(params Claim[] claims)
    {
        var now = time.GetUtcNow();

        var expiresAt = now.AddMinutes(
            options.Value.ExpirationInMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = options.Value.Issuer,
            Audience = options.Value.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = signingCredentials
        };
        return handler.CreateToken(descriptor);
    }

    public string IssueOpaqueToken() =>
        Base64Url.EncodeToString(
            RandomNumberGenerator.GetBytes(32));
}
