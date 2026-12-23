using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Http;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.ValueObjects;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.PublishedPosts;

internal static class GetPublishedPost
{
    public sealed record Response(
        string Title,
        JsonElement Body,
        DateTimeOffset PublishedAt,
        DateTimeOffset? UpdatedAt);

    public sealed record Query(
        string Slug
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<PublishedPostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapGet(
                    "{slug}",
                    async (
                        string slug,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Query(slug),
                            cancellationToken);

                        return result.Match(
                            Results.Ok,
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status200OK)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .WithName("GetPublishedPost");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "GetPublishedPost.NotFound",
            description: "The published post was not found.");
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
            var slug = Slug.Create(query.Slug);

            if (slug.IsError) return slug.Errors;

            var response = await cache.GetOrSetAsync<Response?>(
                $"published-post:{slug.Unwrap()}",
                async (ctx, ct) =>
                {
                    var result = await context.PublishedPosts
                        .AsNoTracking()
                        .Where(p => p.Slug == slug)
                        .Select(p => new
                        {
                            p.PostId,
                            Response = new Response(
                                Title: p.Title,
                                Body: p.Body,
                                PublishedAt: p.PublishedAt,
                                UpdatedAt: p.UpdatedAt)
                        })
                        .SingleOrDefaultAsync(ct);

                    if (result is null)
                    {
                        ctx.Tags =
                        [
                            $"published-post:{slug.Unwrap()}",
                            "published-posts"
                        ];
                        return null;
                    }
                    ctx.Tags =
                    [
                        $"published-post:{result.PostId}",
                        "published-posts"
                    ];
                    return result.Response;
                },
                token: cancellationToken);

            return response switch
            {
                not null => response,
                null => Errors.NotFound,
            };
        }
    }
}
