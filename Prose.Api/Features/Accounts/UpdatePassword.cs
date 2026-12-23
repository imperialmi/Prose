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
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Accounts;

internal static class UpdatePassword
{
    public sealed record Request(string Password);

    public sealed record Response(
        string AccessToken,
        string RefreshToken);

    public sealed record Command(
        Id<Account> AccountId,
        string Password
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<AccountsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPatch(
                    "password",
                    async (
                        Request request,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(
                                Id<Account>.From(principal.Sub),
                                request.Password),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization()
                .WithName("UpdatePassword");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "UpdatePassword.NotFound",
            description: "The account was not found.");

        public static readonly Error NotSet = Error.NotFound(
            code: "UpdatePassword.NotSet",
            description: "The password is not set.");

        public static readonly Error Concurrent = Error.Conflict(
            code: "UpdatePassword.Concurrent",
            description: "The update failed due to a concurrent request.");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache,
        TimeProvider time,
        ITokenIssuer tokenIssuer,
        ITokenHasher tokenHasher,
        IPasswordHasher passwordHasher,
        IOptions<JwtOptions> jwtOptions,
        IOptions<RefreshTokenOptions> options
    ) : IRequestHandler<Command, ErrorOr<Response>>
    {
        public async ValueTask<ErrorOr<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var password = Password.Create(command.Password);

            if (password.IsError) return password.Errors;

            var account = await context.Accounts
                .Include(a => a.PasswordCredential)
                .SingleOrDefaultAsync(
                    a => a.Id == command.AccountId,
                    cancellationToken);

            if (account is null) return Errors.NotFound;

            var passwordCredential = account.PasswordCredential;

            if (passwordCredential is null) return Errors.NotSet;

            var passwordHash = passwordHasher.Hash(password.Unwrap());

            passwordCredential.PasswordHash = passwordHash;

            var oldTokenFamilies = await context.TokenFamilies
                .Where(t =>
                    t.AccountId == command.AccountId &&
                    t.RevokedAt == null)
                .ToListAsync(cancellationToken);

            var now = time.GetUtcNow();

            foreach (var oldTokenFamily in oldTokenFamilies)
            {
                oldTokenFamily.Revoke(now);
            }
            var issuedRefreshToken = tokenIssuer.IssueOpaqueToken();

            var tokenHash = tokenHasher.Hash(issuedRefreshToken);

            var expiresAt = now.AddDays(
                options.Value.ExpirationInDays);

            var tokenFamily = TokenFamily.Create(
                Id<TokenFamily>.Create(),
                account.Id);

            var refreshToken = RefreshToken.Create(
                Id<RefreshToken>.Create(),
                tokenFamily.Id,
                tokenHash,
                expiresAt: expiresAt,
                now: now);

            if (refreshToken.IsError) return refreshToken.Errors;

            context.TokenFamilies.Add(tokenFamily);

            context.RefreshTokens.Add(refreshToken);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Errors.Concurrent;
            }
            var cacheOptions = new FusionCacheEntryOptions(
                TimeSpan.FromMinutes(
                    jwtOptions.Value.ExpirationInMinutes));

            foreach (var oldTokenFamily in oldTokenFamilies)
            {
                await cache.SetAsync(
                    $"{TokenClaimNames.Tfi}:{oldTokenFamily.Id}:revoked",
                    true,
                    cacheOptions,
                    cancellationToken);
            }
            await cache.RemoveByTagAsync(
                $"account:{command.AccountId}",
                token: cancellationToken);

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
