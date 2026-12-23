using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Options;
using Prose.Api.Common.Routing;
using Prose.Api.Common.Services;
using Prose.Api.Data;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Security.Claims;
using Entities = Prose.Api.Domain.Entities;

namespace Prose.Api.Features.Authentication;

internal static class SignIn
{
    public sealed record Request(
        string Email,
        string Password);

    public sealed record Response(
        string AccessToken,
        string RefreshToken);

    public sealed record Command(
        string Email,
        string Password
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<AuthenticationEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPost(
                    "sign-in",
                    async (
                        Request request,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(
                                request.Email,
                                request.Password),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .WithName("SignIn");
    }

    private static class Errors
    {
        public static readonly Error InvalidCredentials = Error.Unauthorized(
            code: "SignIn.InvalidCredentials",
            description: "Invalid sign-in credentials.");
    }

    public sealed class Handler(
        ProseDbContext context,
        TimeProvider time,
        ITokenIssuer tokenIssuer,
        ITokenHasher tokenHasher,
        IPasswordHasher passwordHasher,
        IOptions<RefreshTokenOptions> options
    ) : IRequestHandler<Command, ErrorOr<Response>>
    {
        public async ValueTask<ErrorOr<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var email = Email.Create(command.Email);

            if (email.IsError) return email.Errors;

            var account = await context.Accounts
                .Include(a => a.PasswordCredential)
                .FirstOrDefaultAsync(
                    a => a.Email == email,
                    cancellationToken);

            var verified = passwordHasher.Verify(
                command.Password,
                account?.PasswordCredential?.PasswordHash);

            if (!verified || account is null)
            {
                return Errors.InvalidCredentials;
            }
            var issuedRefreshToken = tokenIssuer.IssueOpaqueToken();

            var tokenHash = tokenHasher.Hash(issuedRefreshToken);

            var now = time.GetUtcNow();

            var expiresAt = now.AddDays(
                options.Value.ExpirationInDays);

            var tokenFamily = TokenFamily.Create(
                Id<TokenFamily>.Create(),
                account.Id);

            var refreshToken = Entities.RefreshToken.Create(
                Id<Entities.RefreshToken>.Create(),
                tokenFamily.Id,
                tokenHash,
                expiresAt: expiresAt,
                now: now);

            if (refreshToken.IsError) return refreshToken.Errors;

            context.TokenFamilies.Add(tokenFamily);

            context.RefreshTokens.Add(refreshToken);

            await context.SaveChangesAsync(cancellationToken);

            var issuedAccessToken = tokenIssuer.IssueJsonWebToken(
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    account.Id.ToString()),
                new Claim(
                    TokenClaimNames.Tfi,
                    tokenFamily.Id.ToString()));

            return new Response(
                AccessToken: issuedAccessToken,
                RefreshToken: issuedRefreshToken);
        }
    }
}
