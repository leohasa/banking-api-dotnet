using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Core.ReadModel;

namespace Banking.Customers.UseCases.List.Core;

internal sealed record ListCustomersQuery(string? Name, int Page, int Size, CustomerSort Sort);

internal sealed class ListCustomersUseCase(ICustomerQueries customers)
{
    public Task<CustomerPage> ExecuteAsync(ListCustomersQuery query, CancellationToken ct) =>
        customers.ListAsync(new CustomerSearchFilter(query.Name, query.Page, query.Size, query.Sort), ct);
}
