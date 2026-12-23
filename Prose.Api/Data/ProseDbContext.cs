using EntityFramework.Exceptions.PostgreSQL;
using Microsoft.EntityFrameworkCore;
using Prose.Api.Domain.Entities;

namespace Prose.Api.Data;

internal sealed class ProseDbContext(
    DbContextOptions<ProseDbContext> options
) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<PasswordCredential> PasswordCredentials => Set<PasswordCredential>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseExceptionProcessor();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ProseDbContext).Assembly);
    }
}
