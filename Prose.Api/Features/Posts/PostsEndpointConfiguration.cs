using Prose.Api.Common.Routing;

namespace Prose.Api.Features.Posts;

internal sealed class PostsEndpointConfiguration :
    EndpointConfiguration<PostsEndpointConfiguration>
{
    public override IEndpointRouteBuilder Configure(
        IEndpointRouteBuilder builder) => builder
            .MapGroup("posts")
            .WithTags("Posts")
            .HasApiVersion(1, 0);
}
