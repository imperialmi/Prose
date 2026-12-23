using Mediator;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Security.Claims;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class UpdatePost
{
    public sealed record Request(
        string Title,
        JsonElement Body);

    public sealed record Command(
        Id<Account> AccountId,
        Id<Post> PostId,
        string Title,
        JsonElement Body
    ) : IRequest<ErrorOr<Nothing>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPut(
                    "{id:guid}",
                    async (
                        Guid id,
                        Request request,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(
                                Id<Account>.From(principal.Sub),
                                Id<Post>.From(id),
                                request.Title,
                                request.Body),
                            cancellationToken);

                        return result.Match(
                            _ => Results.NoContent(),
                            ErrorResults.Problem);
                    })
                .Produces(StatusCodes.Status204NoContent)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization()
                .WithName("UpdatePost");
    }

    private static class Errors
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "UpdatePost.NotFound",
            description: "The post was not found.");

        public static readonly Error Concurrent = Error.Conflict(
            code: "UpdatePost.Concurrent",
            description: "The update failed due to a concurrent request.");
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
            var errors = new List<Error>();

            var title = Title.Create(command.Title);

            if (title.IsError) errors.AddRange(title.Errors);

            var body = Body.Create(command.Body);

            if (body.IsError) errors.AddRange(body.Errors);

            if (errors.Count > 0) return errors;

            var post = await context.Posts
                .Where(p =>
                    p.Id == command.PostId &&
                    p.AccountId == command.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (post is null) return Errors.NotFound;

            post.Title = title;

            post.Body = body;

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Errors.Concurrent;
            }
            await cache.RemoveByTagAsync(
                $"account:{command.AccountId}:post:{command.PostId}",
                token: cancellationToken);

            await cache.RemoveByTagAsync(
                $"account:{command.AccountId}:posts:pages",
                token: cancellationToken);

            return Error.Nothing;
        }
    }
}
