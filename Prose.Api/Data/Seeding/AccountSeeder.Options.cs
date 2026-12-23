using Prose.Api.Common.Options;

namespace Prose.Api.Data.Seeding;

internal sealed partial class AccountSeeder
{
    [Options("Account")]
    public sealed record Options
    {
        public string? Email { get; init; }
        public string? Password { get; init; }
    }
}
