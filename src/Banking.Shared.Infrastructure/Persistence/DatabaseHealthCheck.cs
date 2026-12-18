using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Banking.Shared.Infrastructure.Persistence;

/// <summary>Readiness: the API is not ready while PostgreSQL does not answer. No details are exposed.</summary>
internal sealed class DatabaseHealthCheck(NpgsqlDataSource dataSource) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        try
        {
            await using var command = dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException)
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}
