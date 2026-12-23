using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Globalization;

namespace Prose.Api.Data.Configurations;

internal sealed class PublishedPostConfiguration :
    IEntityTypeConfiguration<PublishedPost>
{
    public void Configure(EntityTypeBuilder<PublishedPost> builder)
    {
        builder.HasKey(p => p.Id);

        builder
            .Property(p => p.Id)
            .HasConversion(
                id => id.Value,
                value => Id<PublishedPost>.From(value))
            .ValueGeneratedNever();

        builder
            .Property(p => p.AccountId)
            .HasConversion(
                id => id.Value,
                value => Id<Account>.From(value));

        builder
            .Property(p => p.PostId)
            .HasConversion(
                id => id.Value,
                value => Id<Post>.From(value));

        builder.ComplexProperty(
            p => p.Title,
            builder => builder
               .Property(t => t.Value)
               .HasColumnName(nameof(PublishedPost.Title))
               .HasMaxLength(Title.MaxLength)
               .IsRequired());

        builder.ComplexProperty(
            p => p.Slug,
            builder => builder
               .Property(s => s.Value)
               .HasColumnName(nameof(PublishedPost.Slug))
               .HasMaxLength(Slug.MaxLength)
               .IsRequired());

        builder.ComplexProperty(
            p => p.Body,
            builder => builder
               .Property(b => b.Value)
               .HasColumnName(nameof(PublishedPost.Body))
               .HasColumnType("jsonb")
               .IsRequired());

        builder
            .Property(p => p.UpdatedOrPublishedAt)
            .HasComputedColumnSql(
                string.Format(
                    CultureInfo.InvariantCulture,
                    @"COALESCE(""{0}"", ""{1}"")",
                    nameof(PublishedPost.UpdatedAt),
                    nameof(PublishedPost.PublishedAt)),
                stored: true);

        builder
            .HasOne(p => p.Account)
            .WithMany(a => a.PublishedPosts)
            .HasForeignKey(p => p.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne(p => p.Post)
            .WithOne(p => p.PublishedPost)
            .HasForeignKey<PublishedPost>(p => p.PostId)
            .OnDelete(DeleteBehavior.NoAction);

        builder
            .HasIndex(p => p.Slug.Value)
            .IsUnique();

        builder
            .HasIndex(p => new { p.UpdatedOrPublishedAt, p.Id })
            .IsDescending(true, true);

        builder
            .Property(p => p.RowVersion)
            .IsRowVersion();
    }
}
