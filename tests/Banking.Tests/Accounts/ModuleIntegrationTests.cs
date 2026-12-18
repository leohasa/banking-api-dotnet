using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using Banking.Tests.Customers;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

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

    [Test]
    public async Task MissingCustomerCannotAcquireAnAccountInTheCombinedHost()
    {
        const long missingCustomerId = long.MaxValue;
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        const string sql = "SELECT count(*) FROM accounts WHERE customer_id = @missingCustomerId";
        var args = new { missingCustomerId };
        var before = await db.ExecuteScalarAsync<long>(sql, args);
        await Assert.That(before).IsEqualTo(0L);

        using var opened = await client.PostAsJsonAsync(
            "/api/accounts", new { customerId = missingCustomerId, type = "SAVINGS" });
        await CustomerTestRequests.ProblemAsync(
            opened, HttpStatusCode.NotFound, "not-found", "/api/accounts", "Cliente no encontrado");

        var path = $"/api/customers/{missingCustomerId}/accounts";
        using var listed = await client.GetAsync(path);
        await CustomerTestRequests.ProblemAsync(
            listed, HttpStatusCode.NotFound, "not-found", path, "Cliente no encontrado");

        var after = await db.ExecuteScalarAsync<long>(sql, args);
        await Assert.That(after).IsEqualTo(before);
    }
}
