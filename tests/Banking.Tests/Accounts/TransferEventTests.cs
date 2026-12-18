using System.Collections.Concurrent;
using System.Net;
using Banking.Accounts.Contracts;
using Banking.Shared.Events;
using Banking.Tests.Support;
using Dapper;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Banking.Tests.Accounts;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class TransferEventTests(BankingApiFactory api)
{
    [Test]
    public async Task PublishesOnlySuccessfulTransferAndListenerSeesCommittedMovements()
    {
        await using var db = new NpgsqlConnection(api.Database.ConnectionString);
        var source = await AccountsTestData.InsertAccountAsync(db, 830001, 100m);
        var target = await AccountsTestData.InsertAccountAsync(db, 830002);
        var probe = new TransferProbe(api.Database.ConnectionString);
        using var host = api.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<IEventListener<TransferCompleted>>(probe)));
        using var client = host.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(830001);

        using var successful = await TransferTests.PostAsync(client, source, target, 10m);
        using var rejected = await TransferTests.PostAsync(client, source, target, 100m);

        await Assert.That(successful.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await Assert.That(rejected.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
        await Assert.That(probe.Deliveries).IsEquivalentTo([(source, target, 830001L, 10m, 2L)]);
    }

    private sealed class TransferProbe(string connectionString) : IEventListener<TransferCompleted>
    {
        public ConcurrentQueue<(long Source, long Target, long Holder, decimal Amount, long CommittedMovements)> Deliveries { get; } = new();

        public async Task OnAsync(TransferCompleted @event, CancellationToken ct)
        {
            await using var connection = new NpgsqlConnection(connectionString);
            var committed = await connection.ExecuteScalarAsync<long>(new CommandDefinition("""
                SELECT count(*) FROM movements
                WHERE account_id IN (@SourceAccountId, @TargetAccountId) AND occurred_at = @OccurredAt
                """, @event, cancellationToken: ct));
            Deliveries.Enqueue((@event.SourceAccountId, @event.TargetAccountId, @event.HolderId, @event.Amount, committed));
        }
    }
}
