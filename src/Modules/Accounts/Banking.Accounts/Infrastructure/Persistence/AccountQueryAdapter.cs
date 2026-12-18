using System.Globalization;
using Banking.Accounts.Contracts;
using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Core.ReadModel;
using Banking.Accounts.UseCases.AccountStatement.Core;
using Dapper;
using Npgsql;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class AccountQueryAdapter(NpgsqlDataSource dataSource)
    : IAccountQueries, IAccountStatementQuery, IAccountLookup,
      Banking.Shared.Infrastructure.Security.IAccountOwnershipLookup
{
    public async Task<IReadOnlyList<AccountDetails>> ListByCustomerAsync(long customerId, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<AccountDetails>(new CommandDefinition("""
            SELECT id, customer_id AS "CustomerId", account_type AS "Type", balance
            FROM accounts WHERE customer_id = @customerId ORDER BY id
            """, new { customerId }, cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<IReadOnlyList<AccountSummary>> FindSummariesByCustomerIdAsync(long customerId, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        var rows = await connection.QueryAsync<AccountSummary>(new CommandDefinition("""
            SELECT id, account_type AS "Type", balance
            FROM accounts WHERE customer_id = @customerId ORDER BY id
            """, new { customerId }, cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<bool> ExistsAsync(long id, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT FROM accounts WHERE id = @id)", new { id }, cancellationToken: ct));
    }

    public async Task<bool> CustomerOwnsAccountAsync(long customerId, long id, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT FROM accounts WHERE id = @id AND customer_id = @customerId)",
            new { id, customerId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<StatementLine>> FindLinesAsync(long accountId, DateOnly from, DateOnly to, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        // PostgreSQL has Guatemala's historical offsets on every host. Convert each midnight separately.
        var parameters = new
        {
            accountId,
            firstDay = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            lastDay = to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        };
        var rows = await connection.QueryAsync<StatementLine>(new CommandDefinition("""
            SELECT occurred_at AS "OccurredAt", movement_type AS "Type", amount, transfer_id AS "TransferId"
            FROM movements
            WHERE account_id = @accountId
              AND occurred_at >= (CAST(@firstDay AS timestamp) AT TIME ZONE 'America/Guatemala')
              AND occurred_at < ((CAST(@lastDay AS timestamp) + INTERVAL '1 day') AT TIME ZONE 'America/Guatemala')
            ORDER BY occurred_at, id
            """, parameters, cancellationToken: ct));
        return rows.AsList();
    }
}
