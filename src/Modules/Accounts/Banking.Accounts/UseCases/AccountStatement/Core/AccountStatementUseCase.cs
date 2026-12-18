using Banking.Accounts.Core.Exceptions;
using Banking.Accounts.Core.Ports.Out;
using Banking.Shared.Errors;

namespace Banking.Accounts.UseCases.AccountStatement.Core;

internal sealed record AccountStatementQuery(long Id, DateOnly From, DateOnly To);

internal sealed record StatementLine(DateTime OccurredAt, string Type, decimal Amount, Guid TransferId);

internal sealed record AccountStatementResult(long AccountId, DateOnly From, DateOnly To, IReadOnlyList<StatementLine> Lines);

internal interface IAccountStatementQuery
{
    Task<IReadOnlyList<StatementLine>> FindLinesAsync(long accountId, DateOnly from, DateOnly to, CancellationToken ct);
}

internal sealed class AccountStatementUseCase(IAccountQueries accounts, IAccountStatementQuery statements)
{
    public async Task<AccountStatementResult> ExecuteAsync(AccountStatementQuery query, CancellationToken ct)
    {
        if (query.From > query.To)
            throw new InvalidDateRangeException();
        if (!await accounts.ExistsAsync(query.Id, ct))
            throw new AccountNotFoundException();

        var lines = await statements.FindLinesAsync(query.Id, query.From, query.To, ct);
        return new AccountStatementResult(query.Id, query.From, query.To, lines);
    }

    private sealed class InvalidDateRangeException()
        : InvalidInputException("La fecha inicial no puede ser posterior a la fecha final");
}
