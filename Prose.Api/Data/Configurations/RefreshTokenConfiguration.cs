using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.Primitives;

namespace Prose.Api.Data.Configurations;

internal sealed class RefreshTokenConfiguration :
    IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.HasKey(r => r.Id);

        builder
            .Property(r => r.Id)
            .HasConversion(
                id => id.Value,
                value => Id<RefreshToken>.From(value))
            .ValueGeneratedNever();

        builder
            .Property(r => r.TokenFamilyId)
            .HasConversion(
                id => id.Value,
                value => Id<TokenFamily>.From(value));

        builder
            .Property(r => r.TokenHash)
            .HasMaxLength(128)
            .IsRequired();

        builder
            .HasOne(r => r.TokenFamily)
            .WithMany(t => t.RefreshTokens)
            .HasForeignKey(r => r.TokenFamilyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasIndex(r => r.TokenHash)
            .IsUnique();

        builder
            .Property(r => r.RowVersion)
            .IsRowVersion();
    }
}
