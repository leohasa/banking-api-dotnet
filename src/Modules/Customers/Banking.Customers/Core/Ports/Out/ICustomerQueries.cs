using Banking.Customers.Core.ReadModel;

namespace Banking.Customers.Core.Ports.Out;

internal interface ICustomerQueries
{
    Task<CustomerDetails?> FindDetailsAsync(long id, CancellationToken ct);
    Task<CustomerPage> ListAsync(CustomerSearchFilter filter, CancellationToken ct);
}
