using System.Net;
using System.Net.Http.Json;
using Banking.Tests.Support;
using Dapper;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Banking.Tests.Parity;

public sealed class DemoDataTests
{
    [Test]
    public async Task DemoDataRequiresOptInAndDoesNotDuplicateOnRestart()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17").Build();
        await postgres.StartAsync();
        var connectionString = postgres.GetConnectionString();
        await using var db = new NpgsqlConnection(connectionString);

        using (var disabled = CreateHost(connectionString, enabled: false))
        using (var client = disabled.CreateClient())
        using (var response = await client.GetAsync("/health/ready"))
            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        await Assert.That(await db.ExecuteScalarAsync<int>("SELECT count(*) FROM app_users")).IsEqualTo(0);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var enabled = CreateHost(connectionString, enabled: true);
            using var client = enabled.CreateClient();
            using var login = await client.PostAsJsonAsync("/api/auth/login",
                new { username = "lucia", password = "Demo#2026" });
            await Assert.That(login.StatusCode).IsEqualTo(HttpStatusCode.OK);
        }
        var counts = await db.QuerySingleAsync<(int Customers, int Accounts, int Users)>("""
            SELECT (SELECT count(*) FROM customers), (SELECT count(*) FROM accounts), (SELECT count(*) FROM app_users)
            """);
        await Assert.That(counts).IsEqualTo((2, 3, 3));
    }

    private static WebApplicationFactory<Program> CreateHost(string connectionString, bool enabled) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Banking"] = connectionString,
                ["Jwt:Secret"] = BankingApiFactory.JwtSecret,
                ["DemoData:Enabled"] = enabled ? "true" : "false",
            }));
        });
}
