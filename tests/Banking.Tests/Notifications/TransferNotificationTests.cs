using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;
using Dapper;
using Npgsql;

namespace Banking.Tests.Notifications;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class TransferNotificationTests(BankingApiFactory api)
{
    [Test]
    public async Task RecordsSentTransferNotificationToSourceHolderAfterCommit()
    {
        var sourceEmail = UniqueEmail.For("transfer.notify.src");
        var targetEmail = UniqueEmail.For("transfer.notify.dst");
        var (sourceHolder, sourceAccount) = await CreateAccountWithBalanceAsync(api, sourceEmail, 500m);
        var (_, targetAccount) = await CreateAccountWithBalanceAsync(api, targetEmail, 0m);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(sourceHolder);
        var response = await client.PostAsJsonAsync("/api/transfers", new
        {
            sourceAccountId = sourceAccount,
            targetAccountId = targetAccount,
            amount = 120.50m,
        });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await Assert.That(await api.Database.NotificationsAsync(sourceEmail, "TRANSFERENCIA"))
            .IsEquivalentTo(["ENVIADA/1"]);
        await Assert.That(await api.Database.NotificationsAsync(targetEmail, "TRANSFERENCIA"))
            .IsEmpty();
    }

    [Test]
    public async Task DoesNotRecordTransferNotificationWhenTransferFails()
    {
        var sourceEmail = UniqueEmail.For("transfer.notify.poor");
        var targetEmail = UniqueEmail.For("transfer.notify.poor.dst");
        var (sourceHolder, sourceAccount) = await CreateAccountWithBalanceAsync(api, sourceEmail, 50m);
        var (_, targetAccount) = await CreateAccountWithBalanceAsync(api, targetEmail, 0m);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(sourceHolder);
        var response = await client.PostAsJsonAsync("/api/transfers", new
        {
            sourceAccountId = sourceAccount,
            targetAccountId = targetAccount,
            amount = 100m,
        });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
        await Assert.That(await api.Database.NotificationsAsync(sourceEmail, "TRANSFERENCIA"))
            .IsEmpty();
    }

    internal static async Task<(long CustomerId, long AccountId)> CreateAccountWithBalanceAsync(
        BankingApiFactory factory, string email, decimal balance)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();

        var customerResponse = await client.PostAsJsonAsync("/api/customers", new { name = "Cliente Transferencia", email });
        await Assert.That(customerResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var customerId = (await customerResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();

        var accountResponse = await client.PostAsJsonAsync("/api/accounts", new { customerId, type = "SAVINGS" });
        await Assert.That(accountResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var accountId = (await accountResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();

        await using var connection = new NpgsqlConnection(factory.Database.ConnectionString);
        await connection.ExecuteAsync("UPDATE accounts SET balance = @balance WHERE id = @accountId", new { balance, accountId });

        return (customerId, accountId);
    }
}

[ClassDataSource<FailingEmailApiFactory>(Shared = SharedType.PerTestSession)]
public class TransferNotificationFailureTests(FailingEmailApiFactory api)
{
    [Test]
    public async Task EmailFailureDoesNotRollBackTransferAndRecordsFailedNotification()
    {
        var sourceEmail = UniqueEmail.For("transfer.fail.src");
        var targetEmail = UniqueEmail.For("transfer.fail.dst");
        var (sourceHolder, sourceAccount) = await TransferNotificationTests.CreateAccountWithBalanceAsync(api, sourceEmail, 500m);
        var (_, targetAccount) = await TransferNotificationTests.CreateAccountWithBalanceAsync(api, targetEmail, 0m);

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(sourceHolder);
        var response = await client.PostAsJsonAsync("/api/transfers", new
        {
            sourceAccountId = sourceAccount,
            targetAccountId = targetAccount,
            amount = 120.50m,
        });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await using var connection = new NpgsqlConnection(api.Database.ConnectionString);
        var sourceBalance = await connection.ExecuteScalarAsync<decimal>(
            "SELECT balance FROM accounts WHERE id = @id", new { id = sourceAccount });
        await Assert.That(sourceBalance).IsEqualTo(379.50m);
        await Assert.That(await api.Database.NotificationsAsync(sourceEmail, "TRANSFERENCIA"))
            .IsEquivalentTo(["FALLIDA/1"]);
    }
}
