using System.Reflection;
using Banking.Identity.Core.Ports.Out;
using Banking.Identity.Infrastructure.Persistence;
using Banking.Identity.Infrastructure.Security;
using Banking.Identity.UseCases.Login.Core;
using Banking.Shared.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Banking.Identity;

/// <summary>The only public entry point of the Identity module.</summary>
public static class IdentityModule
{
    /// <summary>Assembly scanned by FastEndpoints for endpoints and validators.</summary>
    public static Assembly Assembly => typeof(IdentityModule).Assembly;

    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddModuleDbContext<IdentityDbContext>();
        services.AddScoped<IUserRepository, AppUserPersistenceAdapter>();
        services.AddSingleton<IPasswordHasher, BCryptPasswordHasher>();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();
        services.AddScoped<LoginUseCase>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }
}
