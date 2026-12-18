using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

namespace Banking.Tests.Accounts;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class TransferTests(BankingApiFactory api)
{
    [Test]
    public async Task OwnerTransfersFundsAndPersistsBothMovements()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var source = await AccountsTestData.InsertAccountAsync(db, 820001, 500m);
        var target = await AccountsTestData.InsertAccountAsync(db, 820002);
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(820001);

        using var response = await PostAsync(client, source, target, 120.50m);
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await Assert.That(response.Headers.Location).IsNull();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var transferId = body.GetProperty("transferId").GetGuid();
        var occurredAt = body.GetProperty("occurredAt").GetDateTime();
        await Assert.That(body.GetProperty("sourceAccountId").GetInt64()).IsEqualTo(source);
        await Assert.That(body.GetProperty("targetAccountId").GetInt64()).IsEqualTo(target);
        await Assert.That(body.GetProperty("sourceBalance").GetDecimal()).IsEqualTo(379.50m);
        await Assert.That(body.GetProperty("targetBalance").GetDecimal()).IsEqualTo(120.50m);
        await Assert.That(body.GetProperty("amount").GetDecimal()).IsEqualTo(120.50m);
        await Assert.That(await BalanceAsync(db, source)).IsEqualTo(379.50m);
        await Assert.That(await BalanceAsync(db, target)).IsEqualTo(120.50m);
        var movements = await db.QueryAsync<(long AccountId, string Type, decimal Amount, DateTime OccurredAt)>("""
            SELECT account_id, movement_type, amount, occurred_at FROM movements
            WHERE transfer_id = @transferId ORDER BY id
            """, new { transferId });
        await Assert.That(movements).IsEquivalentTo([
            (source, "DEBIT", 120.50m, occurredAt),
            (target, "CREDIT", 120.50m, occurredAt),
        ]);
    }

    [Test]
    [Arguments("none", 401, "unauthorized")]
    [Arguments("teller", 403, "forbidden")]
    [Arguments("non-owner", 403, "forbidden")]
    public async Task OnlySourceOwnerCanTransfer(string caller, int status, string type)
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var source = await AccountsTestData.InsertAccountAsync(db, 820003, 100m);
        var target = await AccountsTestData.InsertAccountAsync(db, 820004);
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = caller switch
        {
            "teller" => TestTokens.Teller(),
            "non-owner" => TestTokens.Customer(820004),
            _ => null,
        };

        using var response = await PostAsync(client, source, target, 10m);
        await AccountOpeningTests.AssertProblemAsync(response, status, type);
        await Assert.That(await BalanceAsync(db, source)).IsEqualTo(100m);
        await Assert.That(await BalanceAsync(db, target)).IsEqualTo(0m);
        await Assert.That(await MovementCountAsync(db, source, target)).IsEqualTo(0L);
    }

    [Test]
    [Arguments("insufficient", 422, "business-rule", "Fondos insuficientes en la cuenta de origen")]
    [Arguments("unknown", 404, "not-found", "Cuenta no encontrada")]
    [Arguments("overflow", 409, "conflict", "Los datos enviados chocan con datos ya registrados")]
    public async Task FailedTransferLeavesBalancesAndMovementsUnchanged(string failure, int status, string type, string detail)
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var source = await AccountsTestData.InsertAccountAsync(db, 820005, 100m);
        var targetBalance = failure == "overflow" ? 99999999999999999.99m : 0m;
        var target = await AccountsTestData.InsertAccountAsync(db, 820006, targetBalance);
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(820005);

        using var response = await PostAsync(client, source, failure == "unknown" ? long.MaxValue : target,
            failure == "insufficient" ? 100.01m : 10m);
        var problem = await AccountOpeningTests.AssertProblemAsync(response, status, type);
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo(detail);
        await Assert.That(await BalanceAsync(db, source)).IsEqualTo(100m);
        await Assert.That(await BalanceAsync(db, target)).IsEqualTo(targetBalance);
        await Assert.That(await MovementCountAsync(db, source, target)).IsEqualTo(0L);
    }

    [Test]
    public async Task RejectsSameAccountAndMoreThanTwoDecimalPlacesBeforeOwnership()
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(820007);
        using var response = await PostAsync(client, 1, 1, 10.001m);
        var problem = await AccountOpeningTests.AssertProblemAsync(response, 400, "validation");
        var errors = problem.GetProperty("errors").EnumerateArray()
            .Select(e => (e.GetProperty("field").GetString()!, e.GetProperty("message").GetString()!));
        await Assert.That(errors).IsEquivalentTo([
            ("amount", "El monto admite como máximo dos decimales"),
            ("differentAccounts", "La cuenta de origen y la de destino deben ser distintas"),
        ]);
    }

    [Test]
    public async Task ConcurrentTransfersCannotBothSpendTheSameBalance()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var source = await AccountsTestData.InsertAccountAsync(db, 820008, 100m);
        var target = await AccountsTestData.InsertAccountAsync(db, 820009);
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(820008);

        var responses = await Task.WhenAll(PostAsync(client, source, target, 80m), PostAsync(client, source, target, 80m));
        using var first = responses[0];
        using var second = responses[1];
        await Assert.That(responses.Select(r => r.StatusCode))
            .IsEquivalentTo([HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity]);
        await Assert.That(await BalanceAsync(db, source)).IsEqualTo(20m);
        await Assert.That(await BalanceAsync(db, target)).IsEqualTo(80m);
        await Assert.That(await MovementCountAsync(db, source, target)).IsEqualTo(2L);
    }

    internal static Task<HttpResponseMessage> PostAsync(HttpClient client, long source, long target, decimal amount) =>
        client.PostAsJsonAsync("/api/transfers", new { sourceAccountId = source, targetAccountId = target, amount });

    private static Task<decimal> BalanceAsync(NpgsqlConnection db, long id) =>
        db.ExecuteScalarAsync<decimal>("SELECT balance FROM accounts WHERE id = @id", new { id });

    private static Task<long> MovementCountAsync(NpgsqlConnection db, long source, long target) =>
        db.ExecuteScalarAsync<long>("SELECT count(*) FROM movements WHERE account_id IN (@source, @target)",
            new { source, target });
}
