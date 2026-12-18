using Banking.Accounts.Contracts;
using Banking.Customers.Contracts;

namespace Banking.Composition.ProfileWithAccounts.Core;

/// <summary>
/// Read composition outside the modules: uses only Customers and Accounts Contracts and joins both views.
/// </summary>
internal sealed class ProfileWithAccountsComposition(ICustomerLookup customers, IAccountLookup accounts)
{
    public async Task<ProfileWithAccountsResult> ExecuteAsync(
        ProfileWithAccountsQuery query, CancellationToken cancellationToken)
    {
        var customer = await customers.FindSummaryByIdAsync(query.CustomerId, cancellationToken)
            ?? throw new CustomerNotFoundException();
        var accountSummaries = await accounts.FindSummariesByCustomerIdAsync(customer.Id, cancellationToken);
        return new ProfileWithAccountsResult(customer, accountSummaries);
    }
}
