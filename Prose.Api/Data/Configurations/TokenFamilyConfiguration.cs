using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.Primitives;

namespace Prose.Api.Data.Configurations;

internal sealed class TokenFamilyConfiguration :
    IEntityTypeConfiguration<TokenFamily>
{
    public void Configure(EntityTypeBuilder<TokenFamily> builder)
    {
        builder.HasKey(t => t.Id);

        builder
            .Property(t => t.Id)
            .HasConversion(
                id => id.Value,
                value => Id<TokenFamily>.From(value))
            .ValueGeneratedNever();

        builder
            .Property(t => t.AccountId)
            .HasConversion(
                id => id.Value,
                value => Id<Account>.From(value));

        builder.HasOne(t => t.Account)
            .WithMany(a => a.TokenFamilies)
            .HasForeignKey(t => t.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .Property(t => t.RowVersion)
            .IsRowVersion();
    }
}
