using System.Security.Cryptography;
using System.Text;

namespace Prose.Api.Common.Services;

internal interface ITokenHasher
{
    string Hash(string token);
}

[Service<ITokenHasher>(ServiceLifetime.Singleton)]
internal sealed class TokenHasher : ITokenHasher
{
    public string Hash(string token) =>
        Convert.ToHexString(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(token)));
}
