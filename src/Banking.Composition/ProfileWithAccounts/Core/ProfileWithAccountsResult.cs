using Banking.Accounts.Contracts;
using Banking.Customers.Contracts;

namespace Banking.Composition.ProfileWithAccounts.Core;

internal sealed record ProfileWithAccountsResult(CustomerSummary Customer, IReadOnlyList<AccountSummary> Accounts);
