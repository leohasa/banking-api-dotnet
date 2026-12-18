using System.Data;
using Banking.Customers.Contracts;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Core.ReadModel;
using Dapper;
using Npgsql;

namespace Banking.Customers.Infrastructure.Persistence;

internal sealed class CustomerQueryAdapter(NpgsqlDataSource dataSource) : ICustomerQueries, ICustomerLookup
{
    private const string DetailsColumns = "id, name, email, photo_reference AS \"PhotoReference\"";

    public async Task<CustomerDetails?> FindDetailsAsync(long id, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<CustomerDetails>(new CommandDefinition(
            $"SELECT {DetailsColumns} FROM customers WHERE id = @id", new { id }, cancellationToken: ct));
    }

    public async Task<bool> ExistsByIdAsync(long id, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM customers WHERE id = @id)", new { id }, cancellationToken: ct));
    }

    public async Task<CustomerSummary?> FindSummaryByIdAsync(long id, CancellationToken ct)
    {
        await using var connection = await dataSource.OpenConnectionAsync(ct);
        return await connection.QuerySingleOrDefaultAsync<CustomerSummary>(new CommandDefinition(
            "SELECT id, name, email FROM customers WHERE id = @id", new { id }, cancellationToken: ct));
    }

    public async Task<CustomerPage> ListAsync(CustomerSearchFilter filter, CancellationToken ct)
    {
        var order = filter.Sort switch
        {
            CustomerSort.NameAscending => "name ASC, id ASC",
            CustomerSort.NameDescending => "name DESC, id ASC",
            CustomerSort.IdAscending => "id ASC",
            CustomerSort.IdDescending => "id DESC",
            _ => throw new ArgumentOutOfRangeException(nameof(filter)),
        };
        // strpos treats SQL wildcard characters in the submitted name as literals.
        const string predicate = "WHERE @Name IS NULL OR strpos(lower(name), lower(@Name)) > 0";
        var sql = $"""
            SELECT {DetailsColumns} FROM customers {predicate}
            ORDER BY {order} LIMIT @Size OFFSET @Offset;
            SELECT count(*) FROM customers {predicate};
            """;
        var parameters = new { filter.Name, filter.Size, Offset = (long)filter.Page * filter.Size };

        await using var connection = await dataSource.OpenConnectionAsync(ct);
        // Keep the rows and total on the same snapshot while customers are being edited or created.
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        using var rows = await connection.QueryMultipleAsync(new CommandDefinition(sql, parameters, transaction, cancellationToken: ct));
        var content = (await rows.ReadAsync<CustomerDetails>()).ToList();
        var total = await rows.ReadSingleAsync<long>();
        await transaction.CommitAsync(ct);

        var totalPages = (int)Math.Min(int.MaxValue, Math.Ceiling((decimal)total / filter.Size));
        return new CustomerPage(content, new CustomerPageMetadata(filter.Size, filter.Page, total, totalPages));
    }
}
