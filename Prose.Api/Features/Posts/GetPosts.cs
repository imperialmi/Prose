using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Pagination;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Data.Pagination;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Security.Claims;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class GetPosts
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
        CursorPage Page
    ) : IRequest<ErrorOr<CursorResponse>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapGet(
                    string.Empty,
                    async (
                        [AsParameters] CursorPage page,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Query(
                                Id<Account>.From(principal.Sub),
                                page),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<CursorResponse>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .RequireAuthorization()
                .WithName("GetPosts");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache
    ) : IRequestHandler<Query, ErrorOr<CursorResponse>>
    {
        public async ValueTask<ErrorOr<CursorResponse>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            return await cache.GetOrSetAsync(
                $"account:{query.AccountId}:posts:page:{query.Page}",
                ct => context.Posts
                    .AsNoTracking()
                    .Where(p => p.AccountId == query.AccountId)
                    .ToCursorResponseAsync(
                        query.Page,
                        mapper: p => new Response(
                            Id: p.Id,
                            Title: p.Title,
                            Slug: p.Slug,
                            Body: p.Body,
                            CreatedAt: p.CreatedAt,
                            UpdatedAt: p.UpdatedAt),
                        selector: p => p.UpdatedOrCreatedAt,
                        tiebreaker: p => p.Id,
                        ct),
                tags:
                [
                    $"account:{query.AccountId}:posts:pages",
                    $"account:{query.AccountId}:posts",
                    $"account:{query.AccountId}",
                ],
                token: cancellationToken);
        }
    }
}
