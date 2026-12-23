using Prose.Api.Common.Routing;

namespace Prose.Api.Features.PublishedPosts;

internal sealed class PublishedPostsEndpointConfiguration :
    EndpointConfiguration<PublishedPostsEndpointConfiguration>
{
    public override IEndpointRouteBuilder Configure(
        IEndpointRouteBuilder builder) => builder
            .MapGroup("published-posts")
            .WithTags("Published Posts")
            .HasApiVersion(1, 0);
}
