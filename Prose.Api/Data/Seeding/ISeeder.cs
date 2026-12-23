using Microsoft.EntityFrameworkCore;

namespace Prose.Api.Data.Seeding;

internal interface ISeeder
{
    bool Seed(DbContext context);

    Task<bool> SeedAsync(
        DbContext context,
        CancellationToken cancellationToken = default);
}
