using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using TUnit.AspNetCore;

namespace Banking.Tests.Support;

public class BankingApiFactory : TestWebApplicationFactory<Program>
{
    public const string JwtSecret = "test-only-secret-long-enough-for-hs256-and-for-the-hs512-negative-test";

    [ClassDataSource<PostgresDatabase>(Shared = SharedType.PerTestSession)]
    public PostgresDatabase Database { get; init; } = null!;

    protected virtual bool SimulateEmailFailure => false;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Banking"] = Database.ConnectionString,
            ["Jwt:Secret"] = JwtSecret,
            ["Notifications:Email:SimulateFailure"] = SimulateEmailFailure.ToString(),
        }));
    }
}

/// <summary>Same API, but the simulated email provider always fails.</summary>
public sealed class FailingEmailApiFactory : BankingApiFactory
{
    protected override bool SimulateEmailFailure => true;
}
