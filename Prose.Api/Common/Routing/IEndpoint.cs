namespace Prose.Api.Common.Routing;

internal interface IEndpoint
{
    IEndpointConventionBuilder MapEndpoint(
        IEndpointRouteBuilder builder);
}

internal interface IEndpoint<TEndpointConfiguration> : IEndpoint
    where TEndpointConfiguration : EndpointConfiguration;
