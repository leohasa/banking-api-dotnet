using Banking.Shared.Events;
using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Banking.Shared.Infrastructure;

public static class PersistenceServiceCollectionExtensions
{
    public const string ConnectionStringName = "Banking";

    /// <summary>One NpgsqlDataSource shared by EF Core and Dapper, plus the after-commit event pipeline.</summary>
    public static IServiceCollection AddBankingPersistence(this IServiceCollection services)
    {
        // Resolved lazily so test hosts can override the connection string.
        services.AddSingleton(sp => NpgsqlDataSource.Create(
            sp.GetRequiredService<IConfiguration>().GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Missing connection string '{ConnectionStringName}'.")));
        services.AddSingleton<AfterCommitEventsInterceptor>();
        services.AddScoped<AfterCommitEvents>();
        services.AddScoped<IEventPublisher>(sp => sp.GetRequiredService<AfterCommitEvents>());
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);
        return services;
    }

    public static IServiceCollection AddModuleDbContext<TContext>(this IServiceCollection services)
        where TContext : ModuleDbContext =>
        services.AddDbContext<TContext>((sp, options) => options
            .UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>())
            .AddInterceptors(sp.GetRequiredService<AfterCommitEventsInterceptor>()));
}
