using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Globalization;

namespace Prose.Api.Data.Configurations;

internal sealed class PostConfiguration :
    IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.HasKey(p => p.Id);

        builder
            .Property(p => p.Id)
            .HasConversion(
                id => id.Value,
                value => Id<Post>.From(value))
            .ValueGeneratedNever();

        builder
            .Property(p => p.AccountId)
            .HasConversion(
                id => id.Value,
                value => Id<Account>.From(value));

        builder.ComplexProperty(
            p => p.Title,
            builder => builder
                .Property(t => t.Value)
                .HasColumnName(nameof(Post.Title))
                .HasMaxLength(Title.MaxLength)
                .IsRequired());

        builder.ComplexProperty(
            p => p.Slug,
            builder => builder
                .Property(s => s.Value)
                .HasColumnName(nameof(Post.Slug))
                .HasMaxLength(Slug.MaxLength)
                .IsRequired());

        builder.ComplexProperty(
            p => p.Body,
            builder => builder
                .Property(b => b.Value)
                .HasColumnName(nameof(Post.Body))
                .HasColumnType("jsonb")
                .IsRequired());

        builder
            .Property(p => p.UpdatedOrCreatedAt)
            .HasComputedColumnSql(
                string.Format(
                    CultureInfo.InvariantCulture,
                    @"COALESCE(""{0}"", ""{1}"")",
                    nameof(Post.UpdatedAt),
                    nameof(Post.CreatedAt)),
                stored: true);

        builder
            .HasOne(p => p.Account)
            .WithMany(a => a.Posts)
            .HasForeignKey(p => p.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasIndex(p => p.Slug.Value)
            .IsUnique();

        builder
            .HasIndex(p => new { p.UpdatedOrCreatedAt, p.Id })
            .IsDescending(true, true);

        builder
            .Property(p => p.RowVersion)
            .IsRowVersion();
    }
}
