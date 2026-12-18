using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Core.ReadModel;

namespace Banking.Customers.UseCases.Get.Core;

internal sealed record GetCustomerQuery(long Id);

internal sealed class GetCustomerUseCase(ICustomerQueries customers)
{
    public async Task<CustomerDetails> ExecuteAsync(GetCustomerQuery query, CancellationToken ct) =>
        await customers.FindDetailsAsync(query.Id, ct) ?? throw new CustomerNotFoundException();
}
