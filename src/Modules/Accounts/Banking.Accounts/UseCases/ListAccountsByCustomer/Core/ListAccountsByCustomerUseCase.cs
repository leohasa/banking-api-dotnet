using Banking.Accounts.Core.Exceptions;
using Banking.Accounts.Core.Ports.Out;
using Banking.Accounts.Core.ReadModel;
using Banking.Customers.Contracts;

namespace Banking.Accounts.UseCases.ListAccountsByCustomer.Core;

internal sealed record ListAccountsByCustomerQuery(long Id);

internal sealed class ListAccountsByCustomerUseCase(ICustomerLookup customers, IAccountQueries accounts)
{
    public async Task<IReadOnlyList<AccountDetails>> ExecuteAsync(ListAccountsByCustomerQuery query, CancellationToken ct)
    {
        if (!await customers.ExistsByIdAsync(query.Id, ct))
            throw new CustomerNotFoundException();

        return await accounts.ListByCustomerAsync(query.Id, ct);
    }
}
