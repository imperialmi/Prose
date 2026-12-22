using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Reflection;

namespace Prose.Api.Common.Routing;

internal static class EndpointConfigurationDependencyInjectionExtensions
{
    public static IServiceCollection AddEndpointConfigurationsFromAssembly(
        this IServiceCollection services,
        Assembly assembly)
    {
        var descriptors = assembly.DefinedTypes
            .Where(type =>
                type is { IsAbstract: false, ContainsGenericParameters: false } &&
                type.IsAssignableTo(typeof(EndpointConfiguration)))
            .Select(type => ServiceDescriptor.Transient(
                typeof(EndpointConfiguration),
                type))
            .ToArray();

        services.TryAddEnumerable(descriptors);

        return services;
    }

    public static void MapEndpointConfigurations(
        this IApplicationBuilder app,
        IEndpointRouteBuilder builder)
    {
        var configurations = app.ApplicationServices.GetServices<EndpointConfiguration>();

        foreach (var configuration in configurations)
        {
            configuration.MapEndpointConfiguration(app, builder);
        }
    }
}
