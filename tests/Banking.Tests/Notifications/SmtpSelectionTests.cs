using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Banking.Customers;
using Banking.Notifications;
using Banking.Notifications.Core.Ports.Out;
using Banking.Notifications.Infrastructure.Email;
using Banking.Shared.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Banking.Tests.Notifications;

public sealed class SmtpSelectionTests
{
    [Test]
    [Arguments("Development")]
    [Arguments("Testing")]
    public async Task NonDockerEnvironmentsKeepTheConsoleAdapter(string environment)
    {
        using var host = CreateHost(environment, 1025);
        await Assert.That(host.Services.GetRequiredService<IEmailSender>()).IsTypeOf<ConsoleEmailSender>();
    }

    [Test]
    public async Task DockerDeliveryTimesOutWhenTheServerNeverGreets()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        using var host = CreateHost("Docker", ((IPEndPoint)listener.LocalEndpoint).Port);
        var sender = host.Services.GetRequiredService<IEmailSender>();
        using var guard = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var timer = Stopwatch.StartNew();
        var connection = listener.AcceptTcpClientAsync(guard.Token).AsTask();
        var delivery = sender.SendAsync("client@example.test", "Test", "Test body", guard.Token);
        var completed = await Task.WhenAny(connection, delivery);
        await Assert.That(ReferenceEquals(completed, connection)).IsTrue();
        using var peer = await connection;
        await Assert.That(() => delivery).Throws<TimeoutException>();
        await Assert.That(timer.Elapsed).IsLessThan(TimeSpan.FromSeconds(5));
    }

    private static IHost CreateHost(string environment, int port)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = environment });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Banking"] = "Host=localhost;Database=unused",
            ["Notifications:Email:Host"] = "127.0.0.1",
            ["Notifications:Email:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Notifications:Email:From"] = "banking@example.test",
        });
        builder.Services.AddBankingPersistence();
        builder.Services.AddCustomersModule();
        builder.Services.AddNotificationsModule();
        return builder.Build();
    }
}
