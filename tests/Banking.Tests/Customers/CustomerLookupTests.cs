using Banking.Customers.Contracts;
using Banking.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace Banking.Tests.Customers;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class CustomerLookupTests(BankingApiFactory api)
{
    [Test]
    public async Task RegisteredLookupReportsExistingAndMissingCustomers()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("lookup");
        var id = await CustomerTestRequests.CreateAsync(client, "Lookup Record", email);
        await using var scope = api.Services.CreateAsyncScope();
        var lookup = scope.ServiceProvider.GetService<ICustomerLookup>();
        await Assert.That(lookup).IsNotNull();
        var ct = CancellationToken.None;

        await Assert.That(await lookup!.ExistsByIdAsync(id, ct)).IsTrue();
        await Assert.That(await lookup.FindSummaryByIdAsync(id, ct)).IsEqualTo(new CustomerSummary(id, "Lookup Record", email));
        await Assert.That(await lookup.ExistsByIdAsync(long.MaxValue, ct)).IsFalse();
        await Assert.That(await lookup.FindSummaryByIdAsync(long.MaxValue, ct)).IsNull();
    }
}
