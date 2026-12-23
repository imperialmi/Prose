using EntityFramework.Exceptions.Common;
using Mediator;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Http;
using Prose.Api.Common.Routing;
using Prose.Api.Data;
using Prose.Api.Data.Exceptions;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Security.Claims;
using System.Text.Json;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Posts;

internal static class CreatePost
{
    public sealed record Request(
        string Title,
        string Slug,
        JsonElement Body);

    public sealed record Response(Guid Id);

    public sealed record Command(
        Id<Account> AccountId,
        string Title,
        string Slug,
        JsonElement Body
    ) : IRequest<ErrorOr<Response>>;

    public sealed class Endpoint :
        IEndpoint<PostsEndpointConfiguration>
    {
        public IEndpointConventionBuilder MapEndpoint(
            IEndpointRouteBuilder builder) => builder
                .MapPost(
                    string.Empty,
                    async (
                        Request request,
                        ClaimsPrincipal principal,
                        ISender sender,
                        CancellationToken cancellationToken) =>
                    {
                        var result = await sender.Send(
                            new Command(
                                Id<Account>.From(principal.Sub),
                                request.Title,
                                request.Slug,
                                request.Body),
                            cancellationToken);

                        return result.Match(
                            response => Results.CreatedAtRoute(
                                "GetPost",
                                new { id = response.Id },
                                response),
                            ErrorResults.Problem);
                    })
                .Produces<Response>(StatusCodes.Status201Created)
                .ProducesProblem(StatusCodes.Status400BadRequest)
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status409Conflict)
                .RequireAuthorization()
                .WithName("CreatePost");
    }

    private static class Errors
    {
        public static readonly Error SlugTaken = Error.Conflict(
            code: "CreatePost.SlugTaken",
            description: "The slug is already taken.");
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
            var errors = new List<Error>();

            var title = Title.Create(command.Title);

            if (title.IsError) errors.AddRange(title.Errors);

            var slug = Slug.Create(command.Slug);

            if (slug.IsError) errors.AddRange(slug.Errors);

            var body = Body.Create(command.Body);

            if (body.IsError) errors.AddRange(body.Errors);

            if (errors.Count > 0) return errors;

            var post = Post.Create(
                Id<Post>.Create(),
                command.AccountId,
                title,
                slug,
                body);

            context.Posts.Add(post);

            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (UniqueConstraintException ex)
                when (ex.InnerConstraintName == "IX_Posts_Slug")
            {
                return Errors.SlugTaken;
            }
            await cache.RemoveByTagAsync(
                $"account:{command.AccountId}:posts:pages",
                token: cancellationToken);

            return new Response(post.Id);
        }
    }
}
