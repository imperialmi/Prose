using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Prose.Api.Common.Claims;
using Prose.Api.Common.Options;
using System.Text;
using ZiggyCreatures.Caching.Fusion;

namespace Prose.Api.Features.Authentication;

internal static class AuthenticationDependencyInjectionExtensions
{
    public static IServiceCollection AddAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>((jwtBearerOptions, jwtOptions, timeProvider) =>
            {
                jwtBearerOptions.TimeProvider = timeProvider;
                jwtBearerOptions.TokenValidationParameters = new()
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtOptions.Value.Issuer,
                    ValidAudience = jwtOptions.Value.Audience,
                    ValidAlgorithms = [jwtOptions.Value.Algorithm],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(jwtOptions.Value.SigningKey)),
                    ClockSkew = TimeSpan.Zero
                };
                jwtBearerOptions.Events = new()
                {
                    OnTokenValidated = OnTokenValidated
                };
                jwtBearerOptions.MapInboundClaims = false;
            });

        return services;
    }

    private static async Task OnTokenValidated(TokenValidatedContext context)
    {
        if (context.Principal is null)
        {
            context.Fail("The token principal is null.");

            return;
        }
        var cache = context.HttpContext.RequestServices.GetRequiredService<IFusionCache>();

        if (await cache.GetOrDefaultAsync<bool>(
            $"{TokenClaimNames.Tfi}:{context.Principal.Tfi}:revoked",
            token: context.HttpContext.RequestAborted))
        {
            context.Fail("The token family has been revoked.");
        }
    }
}
