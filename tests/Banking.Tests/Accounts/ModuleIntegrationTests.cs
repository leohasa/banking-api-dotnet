using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Banking.Tests.Customers;
using Banking.Tests.Support;

namespace Banking.Tests.Accounts;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class ModuleIntegrationTests(BankingApiFactory api)
{
    [Test]
    public async Task AccountRoutesUsePersistedCustomersAndSharedOwnership()
    {
        using var client = api.CreateClient();
        var owner = await CustomerTestRequests.CreateAsync(client, "Account Holder", UniqueEmail.For("account-owner"));
        var other = await CustomerTestRequests.CreateAsync(client, "Other Holder", UniqueEmail.For("account-other"));
        using var opened = await client.PostAsJsonAsync("/api/accounts", new { customerId = owner, type = "SAVINGS" });
        var account = await CustomerTestRequests.BodyAsync(opened, HttpStatusCode.Created);
        var id = account.GetProperty("id").GetInt64();
        var ownerRoute = "0" + owner.ToString(CultureInfo.InvariantCulture);
        var accountRoute = "0" + id.ToString(CultureInfo.InvariantCulture);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(owner);
        using var customer = await client.GetAsync($"/api/customers/{ownerRoute}");
        await Assert.That(customer.StatusCode).IsEqualTo(HttpStatusCode.OK);
        using var listed = await client.GetAsync($"/api/customers/{ownerRoute}/accounts");
        var accounts = await CustomerTestRequests.BodyAsync(listed, HttpStatusCode.OK);
        await Assert.That(accounts.GetArrayLength()).IsEqualTo(1);
        await Assert.That(accounts[0].GetProperty("id").GetInt64()).IsEqualTo(id);

        var statementPath = $"/api/accounts/{accountRoute}/statement?from=2026-01-01&to=2026-01-02";
        using var statement = await client.GetAsync(statementPath);
        await Assert.That(statement.StatusCode).IsEqualTo(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(other);
        using var forbidden = await client.GetAsync(statementPath);
        await AccountOpeningTests.AssertProblemAsync(forbidden, 403, "forbidden");
    }
}
