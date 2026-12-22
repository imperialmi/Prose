namespace Prose.Api.Data.Diagnostics;

internal static class ProseDbHealthCheckExtensions
{
    public static IHealthChecksBuilder AddProseDbHealthCheck(
        this IHealthChecksBuilder builder,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Connection string 'Database' is not configured.");

        return builder.AddNpgSql(
            connectionString,
            name: "prosedb",
            tags: ["ready"]);
    }
}
