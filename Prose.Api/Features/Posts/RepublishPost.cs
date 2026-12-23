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
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class RepublishPost
{
    public sealed record Command(
        Id<Account> AccountId,
        Id<Post> PostId
    ) : IRequest<ErrorOr<Nothing>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPost(
                    "{id:guid}/republish",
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
                            _ => Results.NoContent(),
                            ErrorResults.Problem);
                    })
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization()
                .WithName("RepublishPost");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "RepublishPost.NotFound",
            description: "The post was not found.");

        public static readonly Error NotPublished = Error.NotFound(
            code: "RepublishPost.NotPublished",
            description: "The post is not published.");

        public static readonly Error Concurrent = Error.Conflict(
            code: "RepublishPost.Concurrent",
            description: "The republish failed due to a concurrent request.");
    }

    public sealed class Handler(
        ProseDbContext context,
        IFusionCache cache
    ) : IRequestHandler<Command, ErrorOr<Nothing>>
    {
        public async ValueTask<ErrorOr<Nothing>> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            var post = await context.Posts
                .Include(p => p.PublishedPost)
                .Where(p =>
                    p.Id == command.PostId &&
                    p.AccountId == command.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (post is null) return Errors.NotFound;

            var publishedPost = post.PublishedPost;

            if (publishedPost is null) return Errors.NotPublished;

            publishedPost.Title = post.Title;

            publishedPost.Body = post.Body;

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Errors.Concurrent;
            }
            await cache.RemoveByTagAsync(
                $"published-post:{command.PostId}",
                token: cancellationToken);

            await cache.RemoveByTagAsync(
                "published-posts:pages",
                token: cancellationToken);

            return Error.Nothing;
        }
    }
}
