using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Parity;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class ApiParityTests(BankingApiFactory api)
{
    [Test]
    public async Task StatusIsPublicAndMatchesTheReference()
    {
        using var client = api.CreateClient();
        using var reply = await client.GetAsync("/api/status");
        await Assert.That(reply.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await reply.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        await Assert.That(body!.Count).IsEqualTo(2);
        await Assert.That(body["status"]).IsEqualTo("ok");
        await Assert.That(body["service"]).IsEqualTo("banking-api");
    }

    [Test]
    [Arguments(null)]
    [Arguments("accepted-Trace-123")]
    [Arguments("invalid trace")]
    [Arguments("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task TraceHeaderAndProblemUseTheSameSafeId(string? requested)
    {
        using var client = api.CreateClient();
        if (requested is not null)
            client.DefaultRequestHeaders.Add("X-Trace-Id", requested);
        using var reply = await client.GetAsync("/api/customers");
        await Assert.That(reply.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(reply.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        var hasHeader = reply.Headers.TryGetValues("X-Trace-Id", out var ids);
        await Assert.That(hasHeader).IsTrue();
        var id = ids!.Single();
        if (requested == "accepted-Trace-123")
            await Assert.That(id).IsEqualTo(requested);
        else
            await Assert.That(Guid.TryParseExact(id, "N", out _)).IsTrue();
        var body = await reply.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(body.GetProperty("traceId").GetString()).IsEqualTo(id);
    }
}
