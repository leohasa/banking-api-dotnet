namespace Banking.Accounts.Contracts;

/// <summary>Read contract published by Accounts for compositions and other modules.</summary>
public interface IAccountLookup
{
    Task<IReadOnlyList<AccountSummary>> FindSummariesByCustomerIdAsync(long customerId, CancellationToken ct);
}
