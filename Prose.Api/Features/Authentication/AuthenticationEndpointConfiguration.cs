using Prose.Api.Common.Routing;

namespace Prose.Api.Features.Authentication;

internal sealed class AuthenticationEndpointConfiguration :
    EndpointConfiguration<AuthenticationEndpointConfiguration>
{
    public override IEndpointRouteBuilder Configure(
        IEndpointRouteBuilder builder) => builder
            .MapGroup("authentication")
            .WithTags("Authentication")
            .HasApiVersion(1, 0);
}
