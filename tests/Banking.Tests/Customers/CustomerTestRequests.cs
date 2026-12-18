using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Customers;

internal static class CustomerTestRequests
{
    public static async Task<long> CreateAsync(HttpClient client, string name, string email)
    {
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.PostAsJsonAsync("/api/customers", new { name, email });
        var body = await BodyAsync(response, HttpStatusCode.Created);
        return body.GetProperty("id").GetInt64();
    }

    public static async Task<JsonElement> BodyAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        await Assert.That(response.StatusCode).IsEqualTo(status);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    public static async Task<JsonElement> ProblemAsync(
        HttpResponseMessage response, HttpStatusCode status, string type, string path, string? detail = null)
    {
        var body = await BodyAsync(response, status);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        await Assert.That(body.GetProperty("status").GetInt32()).IsEqualTo((int)status);
        await Assert.That(body.GetProperty("type").GetString()).IsEqualTo($"https://banking.example/problems/{type}");
        await Assert.That(body.GetProperty("instance").GetString()).IsEqualTo(path);
        await Assert.That(body.GetProperty("traceId").GetString()).IsNotNull();
        if (status == HttpStatusCode.Unauthorized)
        {
            await Assert.That(response.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        }

        if (detail is not null)
        {
            await Assert.That(body.GetProperty("detail").GetString()).IsEqualTo(detail);
        }

        return body;
    }
}
