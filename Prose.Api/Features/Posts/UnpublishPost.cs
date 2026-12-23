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

internal static class UnpublishPost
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
                .MapDelete(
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
                            _ => Results.NoContent(),
                            ErrorResults.Problem);
                    })
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .RequireAuthorization()
                .WithName("UnpublishPost");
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
            await context.PublishedPosts
                .Where(p =>
                    p.PostId == command.PostId &&
                    p.AccountId == command.AccountId)
                .ExecuteDeleteAsync(cancellationToken);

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
