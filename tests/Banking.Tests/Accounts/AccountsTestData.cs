using Dapper;
using Npgsql;

namespace Banking.Tests.Accounts;

internal static class AccountsTestData
{
    public static Task<long> InsertAccountAsync(NpgsqlConnection connection, long customerId, decimal balance = 0m) =>
        connection.ExecuteScalarAsync<long>("""
            INSERT INTO accounts (customer_id, account_type, balance)
            VALUES (@customerId, 'SAVINGS', @balance) RETURNING id
            """, new { customerId, balance });
}
