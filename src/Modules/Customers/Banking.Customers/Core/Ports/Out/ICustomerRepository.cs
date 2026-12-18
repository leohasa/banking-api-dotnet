using Banking.Customers.Domain;

namespace Banking.Customers.Core.Ports.Out;

/// <summary>Output port: defined by the core, implemented by the persistence adapter.</summary>
internal interface ICustomerRepository
{
    Task<Customer> SaveAsync(Customer customer, CancellationToken cancellationToken);

    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);

    Task<Customer?> FindForUpdateAsync(long id, CancellationToken ct);
}
