using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

namespace Banking.Tests.Accounts;

[ClassDataSource<AccountsApiFactory>(Shared = SharedType.PerTestSession)]
public class AccountOpeningTests(AccountsApiFactory api)
{
    [Test]
    public async Task TellerOpensAnAccountAndOwnerListsIt()
    {
        const long customerId = 800001;
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var opened = await client.PostAsJsonAsync("/api/accounts", new { customerId, type = "SAVINGS" });

        await Assert.That(opened.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await Assert.That(opened.Headers.Location).IsNull();
        var account = await opened.Content.ReadFromJsonAsync<JsonElement>();
        var id = account.GetProperty("id").GetInt64();
        await Assert.That(account.GetProperty("customerId").GetInt64()).IsEqualTo(customerId);
        await Assert.That(account.GetProperty("type").GetString()).IsEqualTo("SAVINGS");
        await Assert.That(account.GetProperty("balance").GetDecimal()).IsEqualTo(0m);

        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var saved = await db.QuerySingleAsync<(long CustomerId, string Type, decimal Balance)>(
            "SELECT customer_id, account_type, balance FROM accounts WHERE id = @id", new { id });
        await Assert.That(saved).IsEqualTo((customerId, "SAVINGS", 0m));
        _ = await AccountsTestData.InsertAccountAsync(db, 800003);
        var second = await AccountsTestData.InsertAccountAsync(db, customerId, 5m);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(customerId);
        using var listed = await client.GetAsync($"/api/customers/{customerId}/accounts?id=800003");
        await Assert.That(listed.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var accounts = await listed.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(accounts.GetArrayLength()).IsEqualTo(2);
        await Assert.That(accounts[0].GetProperty("id").GetInt64()).IsEqualTo(id);
        await Assert.That(accounts[1].GetProperty("id").GetInt64()).IsEqualTo(second);
        await Assert.That(accounts[1].GetProperty("balance").GetDecimal()).IsEqualTo(5m);
    }

    [Test]
    public async Task OpeningForAnUnknownCustomerReturnsNotFound()
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.PostAsJsonAsync("/api/accounts",
            new { customerId = long.MaxValue, type = "CHECKING" });
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        var problem = await AssertProblemAsync(response, 404, "not-found");
        await Assert.That(problem.TryGetProperty("detail", out var detail) ? detail.GetString() : null)
            .IsEqualTo("Cliente no encontrado");
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        await Assert.That(await db.ExecuteScalarAsync<long>(
            "SELECT count(*) FROM accounts WHERE customer_id = @id", new { id = long.MaxValue })).IsEqualTo(0L);

        using var listed = await client.GetAsync($"/api/customers/{long.MaxValue}/accounts");
        var listProblem = await AssertProblemAsync(listed, 404, "not-found");
        await Assert.That(listProblem.GetProperty("detail").GetString()).IsEqualTo("Cliente no encontrado");
    }

    [Test]
    public async Task OwnerListsAnExistingCustomerWithNoAccounts()
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(800002);
        using var response = await client.GetAsync("/api/customers/800002/accounts");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(body.GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task DatabaseRejectsNegativeBalances()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var error = await Assert.That(async () => await db.ExecuteAsync("""
            INSERT INTO accounts (customer_id, account_type, balance) VALUES (800001, 'SAVINGS', -0.01)
            """)).Throws<PostgresException>();
        await Assert.That(error!.ConstraintName).IsEqualTo("ck_accounts_balance");
    }

    [Test]
    [Arguments(false, 401, 401)]
    [Arguments(true, 403, 403)]
    public async Task RoutesRejectUnauthorizedCallers(bool authenticated, int openStatus, int listStatus)
    {
        using var client = api.CreateClient();
        if (authenticated)
            client.DefaultRequestHeaders.Authorization = TestTokens.Customer(800003);
        using var opened = await client.PostAsJsonAsync("/api/accounts",
            new { customerId = 800002, type = "SAVINGS" });
        using var listed = await client.GetAsync("/api/customers/800002/accounts");
        await AssertProblemAsync(opened, openStatus, authenticated ? "forbidden" : "unauthorized");
        await AssertProblemAsync(listed, listStatus, authenticated ? "forbidden" : "unauthorized");
    }

    internal static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, int status, string type)
    {
        await Assert.That((int)response.StatusCode).IsEqualTo(status);
        if (status == 401)
            await Assert.That(response.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("instance").GetString())
            .IsEqualTo(response.RequestMessage!.RequestUri!.AbsolutePath);
        await Assert.That(problem.GetProperty("status").GetInt32()).IsEqualTo(status);
        await Assert.That(problem.GetProperty("type").GetString())
            .IsEqualTo($"https://banking.example/problems/{type}");
        return problem;
    }
}
