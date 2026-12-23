using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.Timestamps;
using Prose.Api.Domain.ValueObjects;

namespace Prose.Api.Domain.Entities;

internal sealed class PublishedPost :
    Entity<PublishedPost>, IPublishedAt, IUpdatedAt
{
    public Id<Account> AccountId { get; }
    public Id<Post> PostId { get; }
    public Title Title { get; set; }
    public Slug Slug { get; }
    public Body Body { get; set; }

    public DateTimeOffset PublishedAt { get; private set; }
    DateTimeOffset IPublishedAt.Value
    {
        get => PublishedAt;
        set => PublishedAt = value;
    }
    public DateTimeOffset? UpdatedAt { get; private set; }
    DateTimeOffset? IUpdatedAt.Value
    {
        get => UpdatedAt;
        set => UpdatedAt = value;
    }

    public DateTimeOffset UpdatedOrPublishedAt { get; }

    public Account Account { get; } = null!;
    public Post Post { get; } = null!;

    public uint RowVersion { get; }

    private PublishedPost(Id<PublishedPost> id) : base(id)
    {
        Title = default!;
        Slug = default!;
        Body = default!;
    }

    private PublishedPost(
        Id<PublishedPost> id,
        Id<Account> accountId,
        Id<Post> postId,
        Title title,
        Slug slug,
        Body body
    ) : base(id)
    {
        AccountId = accountId;
        PostId = postId;
        Title = title;
        Slug = slug;
        Body = body;
    }

    public static PublishedPost Create(
        Id<PublishedPost> id,
        Post post) => new(
            id,
            post.AccountId,
            post.Id,
            post.Title,
            post.Slug,
            post.Body);
}
