using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

namespace Banking.Tests.Accounts;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class AccountStatementTests(BankingApiFactory api)
{
    [Test]
    public async Task OwnerSeesOnlyTheirMovementsInsideTheInclusiveBankDay()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var id = await AccountsTestData.InsertAccountAsync(db, 810001);
        var other = await AccountsTestData.InsertAccountAsync(db, 810002);
        var transferId = Guid.NewGuid();
        await db.ExecuteAsync("""
            INSERT INTO movements (transfer_id, account_id, movement_type, amount, occurred_at)
            VALUES (@transferId, @id, 'CREDIT', 1, '2026-07-10 05:59:59+00'),
                   (@transferId, @id, 'DEBIT', 2, '2026-07-10 06:00:00+00'),
                   (@transferId, @id, 'CREDIT', 3, '2026-07-10 06:00:00+00'),
                   (@transferId, @id, 'CREDIT', 4, '2026-07-11 05:59:59+00'),
                   (@transferId, @id, 'DEBIT', 5, '2026-07-11 06:00:00+00'),
                   (@transferId, @other, 'CREDIT', 6, '2026-07-10 12:00:00+00')
            """, new { transferId, id, other });

        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(810001);
        using var response = await client.GetAsync($"/api/accounts/{id}/statement?from=2026-07-10&to=2026-07-10&id={other}");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(body.GetProperty("accountId").GetInt64()).IsEqualTo(id);
        await Assert.That(body.GetProperty("from").GetString()).IsEqualTo("2026-07-10");
        await Assert.That(body.GetProperty("to").GetString()).IsEqualTo("2026-07-10");
        var lines = body.GetProperty("lines");
        await Assert.That(lines.GetArrayLength()).IsEqualTo(3);
        await Assert.That(lines[0].GetProperty("amount").GetDecimal()).IsEqualTo(2m);
        await Assert.That(lines[0].GetProperty("type").GetString()).IsEqualTo("DEBIT");
        await Assert.That(lines[0].GetProperty("transferId").GetGuid()).IsEqualTo(transferId);
        await Assert.That(lines[0].GetProperty("occurredAt").GetDateTimeOffset())
            .IsEqualTo(new DateTimeOffset(2026, 7, 10, 6, 0, 0, TimeSpan.Zero));
        await Assert.That(lines[1].GetProperty("amount").GetDecimal()).IsEqualTo(3m);
        await Assert.That(lines[2].GetProperty("amount").GetDecimal()).IsEqualTo(4m);

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var empty = await client.GetAsync($"/api/accounts/{id}/statement?from=2026-07-01&to=2026-07-01");
        await Assert.That(empty.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var emptyBody = await empty.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(emptyBody.GetProperty("lines").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task HistoricalBankDayUsesGuatemalasDaylightSavingOffset()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var id = await AccountsTestData.InsertAccountAsync(db, 810005);
        await db.ExecuteAsync("""
            INSERT INTO movements (transfer_id, account_id, movement_type, amount, occurred_at)
            VALUES (@transferId, @id, 'DEBIT', 1, '2006-05-01 04:59:59+00'),
                   (@transferId, @id, 'CREDIT', 2, '2006-05-01 05:00:00+00'),
                   (@transferId, @id, 'CREDIT', 3, '2006-05-02 05:00:00+00')
            """, new { transferId = Guid.NewGuid(), id });

        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.GetAsync($"/api/accounts/{id}/statement?from=2006-05-01&to=2006-05-01");
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var lines = body.GetProperty("lines");
        await Assert.That(lines.GetArrayLength()).IsEqualTo(1);
        await Assert.That(lines[0].GetProperty("amount").GetDecimal()).IsEqualTo(2m);
    }

    [Test]
    [Arguments(false, 401)]
    [Arguments(true, 403)]
    public async Task StatementRejectsUnauthenticatedAndNonOwnerCallers(bool authenticated, int status)
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var id = await AccountsTestData.InsertAccountAsync(db, 810003);
        using var client = api.CreateClient();
        if (authenticated)
            client.DefaultRequestHeaders.Authorization = TestTokens.Customer(810004);

        using var response = await client.GetAsync($"/api/accounts/{id}/statement?from=invalid&to=2026-07-10");
        await AccountOpeningTests.AssertProblemAsync(response, status, authenticated ? "forbidden" : "unauthorized");
    }

    [Test]
    [Arguments("from=2026-07-11&to=2026-07-10", 400, "invalid-input", "La fecha inicial no puede ser posterior a la fecha final")]
    [Arguments("from=2026-07-10&to=2026-07-10", 404, "not-found", "Cuenta no encontrada")]
    public async Task TellerGetsTheExpectedProblemForRangeOrMissingAccount(string query, int status, string type, string detail)
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.GetAsync($"/api/accounts/{long.MaxValue}/statement?{query}");
        var problem = await AccountOpeningTests.AssertProblemAsync(response, status, type);
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo(detail);
    }
}
