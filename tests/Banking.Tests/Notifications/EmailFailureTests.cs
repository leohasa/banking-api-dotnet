using System.Net;
using System.Net.Http.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Notifications;

/// <summary>The email provider fails: the registration is committed anyway and the notice is recorded as failed.</summary>
[ClassDataSource<FailingEmailApiFactory>(Shared = SharedType.PerTestSession)]
public class EmailFailureTests(FailingEmailApiFactory api)
{
    [Test]
    public async Task EmailFailureDoesNotRollBackRegistrationAndIsRecorded()
    {
        var email = UniqueEmail.For("sara.falla");
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();

        var response = await client.PostAsJsonAsync("/api/customers", new { name = "Sara Falla", email });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        await Assert.That(await api.Database.CountCustomersAsync(email)).IsEqualTo(1);
        await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEquivalentTo(["FALLIDA/1"]);
    }
}
