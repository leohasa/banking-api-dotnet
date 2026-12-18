using System.Text;
using Banking.Api.Errors;
using Banking.Shared.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Banking.Api.Security;

/// <summary>
/// Stateless resource server: every request carries its JWT and the API validates it by itself
/// (signature, expiry and issuer). Endpoints declare their roles; FastEndpoints denies by default.
/// </summary>
internal static class SecurityServiceCollectionExtensions
{
    public static IServiceCollection AddBankingSecurity(this IServiceCollection services)
    {
        services.AddOptions<JwtSettings>()
            .BindConfiguration(JwtSettings.Section)
            // HS256 needs a key of at least 256 bits (32 bytes).
            .Validate(s => !string.IsNullOrWhiteSpace(s.Secret) && Encoding.UTF8.GetByteCount(s.Secret) >= 32,
                "Jwt:Secret must have at least 32 bytes")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, settings) =>
            {
                var jwt = settings.Value;
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = false,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    NameClaimType = "sub",
                    RoleClaimType = "role",
                    // Same tolerance as the Java reference (Nimbus: 60 s); the .NET default is 5 minutes.
                    ClockSkew = TimeSpan.FromSeconds(60),
                };
                options.Events = new JwtBearerEvents
                {
                    // Missing, expired or badly signed token.
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        context.Response.Headers.WWWAuthenticate = "Bearer";
                        await Problems.WriteAsync(context.HttpContext, Problems.Of(401, "unauthorized",
                            "No autenticado", "Se requiere un token válido"));
                    },
                    // Valid token without the required role.
                    OnForbidden = context => Problems.WriteAsync(context.HttpContext, Problems.Of(403, "forbidden",
                        "Acceso denegado", "No tiene permiso para realizar esta operación")),
                };
            });
        services.TryAddScoped<IAccountOwnershipLookup, NullAccountOwnershipLookup>();
        services.AddScoped<ResourceOwnership>();
        services.AddScoped<IAuthorizationHandler, CustomerOwnerHandler>();
        services.AddScoped<IAuthorizationHandler, AccountOwnerHandler>();
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build())
            .AddPolicy(AuthorizationPolicies.TellerOrCustomerOwner, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new CustomerOwnerRequirement()))
            .AddPolicy(AuthorizationPolicies.TellerOrAccountOwner, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new AccountOwnerRequirement()));
        return services;
    }
}
