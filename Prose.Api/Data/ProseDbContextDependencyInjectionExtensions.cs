using Microsoft.EntityFrameworkCore;

namespace Prose.Api.Data;

internal static class ProseDbContextDependencyInjectionExtensions
{
    public static IServiceCollection AddProseDbContext(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException(
                "Connection string 'Database' is not configured.");

        return services.AddDbContext<ProseDbContext>(options =>
            options.UseNpgsql(connectionString));
    }
}
