using System.Reflection;
using Banking.Composition.ProfileWithAccounts.Core;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Composition;

/// <summary>Cross-module query compositions built strictly on top of module Contracts.</summary>
public static class CompositionModule
{
    public static Assembly Assembly => typeof(CompositionModule).Assembly;

    public static IServiceCollection AddComposition(this IServiceCollection services)
    {
        services.AddScoped<ProfileWithAccountsComposition>();
        return services;
    }
}
