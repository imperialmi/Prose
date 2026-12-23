using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Prose.Api.Common.Services;
using Prose.Api.Domain.Entities;
using Prose.Api.Domain.ErrorOr;
using Prose.Api.Domain.Primitives;
using Prose.Api.Domain.ValueObjects;
using System.Security.Cryptography;
using System.Text;

namespace Prose.Api.Data.Seeding;

[Service<ISeeder>(ServiceLifetime.Singleton)]
internal sealed partial class AccountSeeder(
    IPasswordHasher passwordHasher,
    IOptions<AccountSeeder.Options> options
) : ISeeder
{
    private readonly Id<Account> id =
        Id<Account>.From(
            new Guid(SHA256.HashData(
                Encoding.UTF8.GetBytes("prose_owner"))
                    [..16]));

    public bool Seed(DbContext context)
    {
        var accounts = context.Set<Account>();

        if (accounts.Any(a => a.Id == id))
        {
            return false;
        }
        var passwordCredentials = context.Set<PasswordCredential>();

        return SeedFromOptions(options.Value, accounts, passwordCredentials);
    }

    public async Task<bool> SeedAsync(
        DbContext context,
        CancellationToken cancellationToken = default)
    {
        var accounts = context.Set<Account>();

        if (await accounts.AnyAsync(a => a.Id == id, cancellationToken))
        {
            return false;
        }
        var passwordCredentials = context.Set<PasswordCredential>();

        return SeedFromOptions(options.Value, accounts, passwordCredentials);
    }

    private bool SeedFromOptions(
        Options options,
        DbSet<Account> accounts,
        DbSet<PasswordCredential> passwordCredentials)
    {
        var errors = new List<Error>();

        var email = Email.Create(options.Email);

        if (email.IsError) errors.AddRange(email.Errors);

        var password = Password.Create(options.Password);

        if (password.IsError) errors.AddRange(password.Errors);

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(errors.ToDebugString());
        }
        var account = Account.Create(id, email);

        var passwordCredential = PasswordCredential.Create(
            Id<PasswordCredential>.Create(),
            account.Id,
            passwordHasher.Hash(password.Unwrap()));

        accounts.Add(account);

        passwordCredentials.Add(passwordCredential);

        return true;
    }
}
