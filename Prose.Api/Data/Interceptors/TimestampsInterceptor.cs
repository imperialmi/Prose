using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Prose.Api.Common.Services;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.Timestamps;

namespace Prose.Api.Data.Interceptors;

[Service<IInterceptor>(ServiceLifetime.Singleton)]
internal sealed class TimestampsInterceptor(
    TimeProvider time
) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        SetTimestamps(eventData, time.GetUtcNow());

        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        SetTimestamps(eventData, time.GetUtcNow());

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void SetTimestamps(DbContextEventData eventData, DateTimeOffset now)
    {
        if (eventData.Context is not DbContext context) return;

        foreach (var entry in context.ChangeTracker.Entries<ITimestamp>())
        {
            if (entry.State is EntityState.Added)
            {
                if (entry.Entity is ICreatedAt createdAt)
                {
                    createdAt.Value = now;
                }
                if (entry.Entity is IPublishedAt publishedAt)
                {
                    publishedAt.Value = now;
                }
            }
            if (entry.State is EntityState.Modified)
            {
                if (entry.Entity is IUpdatedAt updatedAt)
                {
                    updatedAt.Value = now;
                }
            }
        }
    }
}
