using Banking.Accounts.Core.Exceptions;
using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Domain;
using Banking.Customers.Contracts;

namespace Banking.Accounts.UseCases.OpenAccount.Core;

internal sealed record OpenAccountCommand(long CustomerId, AccountType Type);

internal sealed record OpenAccountResult(long Id, long CustomerId, AccountType Type, decimal Balance);

internal sealed class OpenAccountUseCase(
    ICustomerLookup customers, IAccountRepository accounts, IAccountsUnitOfWork unitOfWork)
{
    public async Task<OpenAccountResult> ExecuteAsync(OpenAccountCommand command, CancellationToken ct)
    {
        if (!await customers.ExistsByIdAsync(command.CustomerId, ct))
            throw new CustomerNotFoundException();

        await using var tx = await unitOfWork.BeginTransactionAsync(ct);
        var saved = await accounts.SaveAsync(new Account(command.CustomerId, command.Type), ct);
        await tx.CommitAsync(ct);
        return new OpenAccountResult(saved.Id!.Value, saved.CustomerId, saved.Type, saved.Balance.Amount);
    }
}
