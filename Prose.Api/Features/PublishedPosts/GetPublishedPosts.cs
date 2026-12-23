using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Http;
using Prose.Api.Common.Pagination;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Data.Pagination;
using Prose.Api.Domain.ErrorOr;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.PublishedPosts;

internal static class GetPublishedPosts
{
    public sealed record Response(
        string Title,
        string Slug,
        JsonElement Body,
        DateTimeOffset PublishedAt,
        DateTimeOffset? UpdatedAt);

    public sealed record Query(
        CursorPage Page
    ) : IRequest<ErrorOr<CursorResponse>>;

    public sealed class Endpoint :
        IEndpoint<PublishedPostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapGet(
                    string.Empty,
                    async (
                        [AsParameters] CursorPage page,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Query(page),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<CursorResponse>(StatusCodes.Status200OK)
                .WithName("GetPublishedPosts");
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
                $"published-posts:page:{query.Page}",
                ct => context.PublishedPosts
                    .AsNoTracking()
                    .ToCursorResponseAsync(
                        query.Page,
                        mapper: p => new Response(
                            Title: p.Title,
                            Slug: p.Slug,
                            Body: p.Body,
                            PublishedAt: p.PublishedAt,
                            UpdatedAt: p.UpdatedAt),
                        selector: p => p.UpdatedOrPublishedAt,
                        tiebreaker: p => p.Id,
                        ct),
                tags:
                [
                    "published-posts:pages",
                    "published-posts"
                ],
                token: cancellationToken);
        }
    }
}
