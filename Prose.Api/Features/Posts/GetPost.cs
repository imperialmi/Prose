using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Security.Claims;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class GetPost
{
    public sealed record Response(
        Guid Id,
        string Title,
        string Slug,
        JsonElement Body,
        DateTimeOffset CreatedAt,
        DateTimeOffset? UpdatedAt);

    public sealed record Query(
        Id<Account> AccountId,
        Id<Post> PostId
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapGet(
                    "{id:guid}",
                    async (
                        Guid id,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Query(
                                Id<Account>.From(principal.Sub),
                                Id<Post>.From(id)),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .RequireAuthorization()
                .WithName("GetPost");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "GetPost.NotFound",
            description: "The post was not found.");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache
    ) : IRequestHandler<Query, ErrorOr<Response>>
    {
        public async ValueTask<ErrorOr<Response>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var response = await cache.GetOrSetAsync(
                $"account:{query.AccountId}:post:{query.PostId}",
                ct => context.Posts
                    .AsNoTracking()
                    .Where(p =>
                        p.Id == query.PostId &&
                        p.AccountId == query.AccountId)
                    .Select(p => new Response(
                        Id: p.Id,
                        Title: p.Title,
                        Slug: p.Slug,
                        Body: p.Body,
                        CreatedAt: p.CreatedAt,
                        UpdatedAt: p.UpdatedAt))
                    .SingleOrDefaultAsync(ct),
                tags:
                [
                    $"account:{query.AccountId}:post:{query.PostId}",
                    $"account:{query.AccountId}:posts",
                    $"account:{query.AccountId}",
                ],
                token: cancellationToken);

            return response switch
            {
                not null => response,
                null => Errors.NotFound
            };
        }
    }
}
