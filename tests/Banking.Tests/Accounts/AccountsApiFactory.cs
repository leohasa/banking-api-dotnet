using Banking.Customers.Contracts;
using Banking.Tests.Support;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Tests.Accounts;

public sealed class AccountsApiFactory : BankingApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services => services.AddSingleton<ICustomerLookup, TestCustomerLookup>());
    }

    private sealed class TestCustomerLookup : ICustomerLookup
    {
        public Task<bool> ExistsByIdAsync(long id, CancellationToken ct) => Task.FromResult(id is 800001 or 800002);

        public Task<CustomerSummary?> FindSummaryByIdAsync(long id, CancellationToken ct) =>
            Task.FromResult<CustomerSummary?>(id is 800001 or 800002
                ? new CustomerSummary(id, "Accounts Test Customer", $"accounts.{id}@example.test")
                : null);
    }
}
