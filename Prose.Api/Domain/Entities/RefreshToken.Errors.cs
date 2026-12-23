using Prose.Api.Domain.ErrorOr;

namespace Prose.Api.Domain.Entities;

internal sealed partial class RefreshToken
{
    public static class Errors
    {
        public static readonly Error Expired = Error.Unauthorized(
            code: "RefreshToken.Expired",
            description: "The refresh token has expired.");

        public static readonly Error Invalid = Error.Unauthorized(
            code: "RefreshToken.Invalid",
            description: "The refresh token is invalid.");

        public static readonly Error Revoked = Error.Unauthorized(
            code: "RefreshToken.Revoked",
            description: "The refresh token has been revoked.");

        public static readonly Error Consumed = Error.Unauthorized(
            code: "RefreshToken.Consumed",
            description: "The refresh token has been consumed.");
    }
}
