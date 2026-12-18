namespace Banking.Customers.Contracts;

public interface ICustomerLookup
{
    Task<bool> ExistsByIdAsync(long id, CancellationToken ct);
    Task<CustomerSummary?> FindSummaryByIdAsync(long id, CancellationToken ct);
}
