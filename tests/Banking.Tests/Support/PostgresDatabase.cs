using Banking.Api.Database;
using Dapper;
using Npgsql;
using Testcontainers.PostgreSql;
using TUnit.Core.Interfaces;

namespace Banking.Tests.Support;

/// <summary>
/// Disposable PostgreSQL shared by the whole test session (same image as the Java compose file).
/// The scripts run here once, so API hosts started in parallel never race on the migration.
/// </summary>
public sealed class PostgresDatabase : IAsyncInitializer, IAsyncDisposable
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => container.GetConnectionString();

    public async Task InitializeAsync()
    {
        await container.StartAsync();
        DatabaseMigrator.Apply(ConnectionString);
    }

    public ValueTask DisposeAsync() => container.DisposeAsync();

    public async Task<List<string>> NotificationsAsync(string recipient, string kind)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        var rows = await connection.QueryAsync<string>(
            "SELECT status || '/' || attempts FROM notifications WHERE recipient = @recipient AND kind = @kind ORDER BY id",
            new { recipient, kind });
        return rows.ToList();
    }

    public async Task<long> CountCustomersAsync(string email)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        return await connection.ExecuteScalarAsync<long>(
            "SELECT COUNT(*) FROM customers WHERE email = @email", new { email });
    }

    public async Task InsertUserAsync(string username, string passwordHash, string role, long? customerId)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync(
            "INSERT INTO app_users (username, password_hash, role, customer_id) VALUES (@username, @passwordHash, @role, @customerId)",
            new { username, passwordHash, role, customerId });
    }
}
