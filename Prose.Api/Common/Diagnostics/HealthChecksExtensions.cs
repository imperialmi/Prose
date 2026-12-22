using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Prose.Api.Common.Diagnostics;

internal static class HealthChecksExtensions
{
    public static IEndpointRouteBuilder MapHealthChecks(this IEndpointRouteBuilder builder)
    {
        builder.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("live")
            });

        builder.MapHealthChecks(
            "/health/ready",
            new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains("ready")
            });

        return builder;
    }
}
