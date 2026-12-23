using Microsoft.IdentityModel.JsonWebTokens;
using System.Security.Claims;

namespace Prose.Api.Common.Claims;

internal static class ClaimsPrincipalExtensions
{
    extension(ClaimsPrincipal principal)
    {
        public Guid Sub
        {
            get
            {
                var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

                if (!Guid.TryParse(sub, out var value)) return default;

                return value;
            }
        }

        public Guid Tfi
        {
            get
            {
                var tfi = principal.FindFirstValue(TokenClaimNames.Tfi);

                if (!Guid.TryParse(tfi, out var value)) return default;

                return value;
            }
        }
    }
}
