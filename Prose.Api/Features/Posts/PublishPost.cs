using EntityFramework.Exceptions.Common;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Data.Exceptions;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using System.Security.Claims;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class PublishPost
{
    public sealed record Response(string Slug);

    public sealed record Command(
        Id<Account> AccountId,
        Id<Post> PostId
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPost(
                    "{id:guid}/publish",
                    async (
                        Guid id,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(
                                Id<Account>.From(principal.Sub),
                                Id<Post>.From(id)),
                            cancellationToken);

                        return result.Match(
                            response => Results.CreatedAtRoute(
                                "GetPublishedPost",
                                new { slug = response.Slug },
                                response),
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization()
                .WithName("PublishPost");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "PublishPost.NotFound",
            description: "The post was not found.");

        public static readonly Error Published = Error.Conflict(
            code: "PublishPost.Published",
            description: "The post is already published.");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache
    ) : IRequestHandler<Command, ErrorOr<Response>>
    {
        public async ValueTask<ErrorOr<Response>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var post = await context.Posts
                .AsNoTracking()
                .Where(p =>
                    p.Id == command.PostId &&
                    p.AccountId == command.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (post is null) return Errors.NotFound;

            var publishedPost = PublishedPost.Create(
                Id<PublishedPost>.Create(),
                post);

            context.PublishedPosts.Add(publishedPost);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintException ex)
                when (ex.InnerConstraintName == "IX_PublishedPosts_PostId")
            {
                return Errors.Published;
            }
            await cache.RemoveByTagAsync(
                $"published-post:{publishedPost.Slug}",
                token: cancellationToken);

            await cache.RemoveByTagAsync(
                "published-posts:pages",
                token: cancellationToken);

            return new Response(publishedPost.Slug);
        }
    }
}
