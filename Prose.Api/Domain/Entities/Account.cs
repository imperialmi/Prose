using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.Timestamps;
using Prose.Api.Domain.ValueObjects;

namespace Prose.Api.Domain.Entities;

internal sealed class Account :
    Entity<Account>, ICreatedAt, IUpdatedAt
{
    public Email Email { get; set; }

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

    public PasswordCredential? PasswordCredential { get; }
    public ICollection<TokenFamily> TokenFamilies { get; } = [];
    public ICollection<Post> Posts { get; } = [];
    public ICollection<PublishedPost> PublishedPosts { get; } = [];

    public uint RowVersion { get; }

    private Account(Id<Account> id) : base(id)
    {
        Email = default!;
    }

    private Account(
        Id<Account> id,
        Email email
    ) : base(id)
    {
        Email = email;
    }

    public static Account Create(
        Id<Account> id,
        Email email) => new(
            id,
            email);
}
