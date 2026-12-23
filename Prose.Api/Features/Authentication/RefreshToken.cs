using FluentValidation;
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
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Security.Claims;
using ZiggyCreatures.Caching.Fusion;
using Entities = Prose.Api.Domain.Entities;

namespace Prose.Api.Features.Authentication;

internal static class RefreshToken
{
    public sealed record Request(string RefreshToken);

    public sealed record Response(
        string AccessToken,
        string RefreshToken);

    public sealed record Command(
        string RefreshToken
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<AuthenticationEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPost(
                    "refresh-token",
                    async (
                        Request request,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(request.RefreshToken),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .WithName("RefreshToken");
    }

    public sealed class Validator : AbstractValidator<Command>
    {
        public Validator()
        {
            RuleFor(c => c.RefreshToken).NotEmpty();
        }
    }

    private static class Errors
    {
        public static readonly Error Concurrent = Error.Conflict(
            code: "RefreshToken.Concurrent",
            description: "The refresh failed due to a concurrent request.");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache,
        TimeProvider time,
        ITokenIssuer tokenIssuer,
        ITokenHasher tokenHasher,
        IOptions<JwtOptions> jwtOptions,
        IOptions<RefreshTokenOptions> options
    ) : IRequestHandler<Command, ErrorOr<Response>>
    {
        public async ValueTask<ErrorOr<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var tokenHash = tokenHasher.Hash(command.RefreshToken);

            var refreshToken = await context.RefreshTokens
                .Include(r => r.TokenFamily)
                .FirstOrDefaultAsync(
                    r => r.TokenHash == tokenHash,
                    cancellationToken);

            if (refreshToken is not { TokenFamily: var tokenFamily })
            {
                return Entities.RefreshToken.Errors.Invalid;
            }
            var issuedRefreshToken = tokenIssuer.IssueOpaqueToken();

            var newTokenHash = tokenHasher.Hash(issuedRefreshToken);

            var now = time.GetUtcNow();

            var expiresAt = now.AddDays(
                options.Value.ExpirationInDays);

            var newRefreshToken = refreshToken.Rotate(
                Id<Entities.RefreshToken>.Create(),
                tokenFamily,
                newTokenHash,
                expiresAt: expiresAt,
                now: now);

            if (newRefreshToken.IsError)
            {
                if (newRefreshToken.Errors.Contains(
                    Entities.RefreshToken.Errors.Consumed))
                {
                    tokenFamily.Revoke(now);

                    await context.SaveChangesAsync(cancellationToken);

                    await cache.SetAsync(
                        $"{TokenClaimNames.Tfi}:{tokenFamily.Id}:revoked",
                        true,
                        new FusionCacheEntryOptions(
                            TimeSpan.FromMinutes(
                                jwtOptions.Value.ExpirationInMinutes)),
                        cancellationToken);
                }
                return newRefreshToken.Errors;
            }
            context.RefreshTokens.Add(newRefreshToken);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Errors.Concurrent;
            }
            var issuedAccessToken = tokenIssuer.IssueJsonWebToken(
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    tokenFamily.AccountId.ToString()),
                new Claim(
                    TokenClaimNames.Tfi,
                    tokenFamily.Id.ToString()));

            return new Response(
                AccessToken: issuedAccessToken,
                RefreshToken: issuedRefreshToken);
        }
    }
}
