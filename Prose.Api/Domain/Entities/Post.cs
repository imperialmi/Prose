using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.Timestamps;
using Prose.Api.Domain.ValueObjects;

namespace Prose.Api.Domain.Entities;

internal sealed class Post :
    Entity<Post>, ICreatedAt, IUpdatedAt
{
    public Id<Account> AccountId { get; }
    public Title Title { get; set; }
    public Slug Slug { get; }
    public Body Body { get; set; }

    public DateTimeOffset CreatedAt { get; private set; }
    DateTimeOffset ICreatedAt.Value
    {
        get => CreatedAt;
        set => CreatedAt = value;
    }
    public DateTimeOffset? UpdatedAt { get; private set; }
    DateTimeOffset? IUpdatedAt.Value
    {
        get => UpdatedAt;
        set => UpdatedAt = value;
    }

    public DateTimeOffset UpdatedOrCreatedAt { get; }

    public Account Account { get; } = null!;
    public PublishedPost? PublishedPost { get; }

    public uint RowVersion { get; }

    private Post(Id<Post> id) : base(id)
    {
        Title = default!;
        Slug = default!;
        Body = default!;
    }

    private Post(
        Id<Post> id,
        Id<Account> accountId,
        Title title,
        Slug slug,
        Body body
    ) : base(id)
    {
        AccountId = accountId;
        Title = title;
        Slug = slug;
        Body = body;
    }

    public static Post Create(
        Id<Post> id,
        Id<Account> accountId,
        Title title,
        Slug slug,
        Body body) => new(
            id,
            accountId,
            title,
            slug,
            body);
}
