using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Composition;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class ProfileWithAccountsEndpointTests(BankingApiFactory api)
{
    [Test]
    public async Task CombinesCustomerProfileWithItsAccounts()
    {
        var email = UniqueEmail.For("profile.ok");
        var customerId = await CreateCustomerAsync("Sofia Mendez", email);
        var checking = await OpenAccountAsync(customerId, "CHECKING");
        var savings = await OpenAccountAsync(customerId, "SAVINGS");

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var response = await client.GetAsync($"/api/customers/{customerId}/profile-with-accounts");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var customer = body.GetProperty("customer");
        await Assert.That(customer.GetProperty("id").GetInt64()).IsEqualTo(customerId);
        await Assert.That(customer.GetProperty("name").GetString()).IsEqualTo("Sofia Mendez");
        await Assert.That(customer.GetProperty("email").GetString()).IsEqualTo(email);

        var accounts = body.GetProperty("accounts").EnumerateArray().ToList();
        await Assert.That(accounts.Count).IsEqualTo(2);
        await Assert.That(accounts[0].GetProperty("id").GetInt64()).IsEqualTo(checking);
        await Assert.That(accounts[0].GetProperty("type").GetString()).IsEqualTo("CHECKING");
        await Assert.That(accounts[0].GetProperty("balance").GetDecimal()).IsEqualTo(0m);
        await Assert.That(accounts[1].GetProperty("id").GetInt64()).IsEqualTo(savings);
        await Assert.That(accounts[1].GetProperty("type").GetString()).IsEqualTo("SAVINGS");
    }

    [Test]
    public async Task ReturnsEmptyAccountListForCustomerWithoutAccounts()
    {
        var customerId = await CreateCustomerAsync("Pedro Castillo", UniqueEmail.For("profile.empty"));

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var response = await client.GetAsync($"/api/customers/{customerId}/profile-with-accounts");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(body.GetProperty("customer").GetProperty("name").GetString()).IsEqualTo("Pedro Castillo");
        await Assert.That(body.GetProperty("accounts").GetArrayLength()).IsEqualTo(0);
    }

    [Test]
    public async Task ReturnsNotFoundForMissingCustomer()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();

        var response = await client.GetAsync("/api/customers/999999/profile-with-accounts");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.NotFound);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Cliente no encontrado");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo("/api/customers/999999/profile-with-accounts");
    }

    [Test]
    public async Task RejectsNonPositiveId()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();

        var response = await client.GetAsync("/api/customers/-1/profile-with-accounts");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var firstError = problem.GetProperty("errors")[0];
        await Assert.That(firstError.GetProperty("field").GetString()).IsEqualTo("id");
        await Assert.That(firstError.GetProperty("message").GetString()).IsEqualTo("El identificador debe ser positivo");
    }

    [Test]
    public async Task RequiresToken()
    {
        var response = await api.CreateClient().GetAsync("/api/customers/1/profile-with-accounts");

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(response.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");
    }

    [Test]
    public async Task CustomerSeesOwnProfileWithAccountsButNotAnotherCustomers()
    {
        var ownId = await CreateCustomerAsync("Duena Perfil", UniqueEmail.For("profile.own"));
        var otherId = await CreateCustomerAsync("Ajeno Perfil", UniqueEmail.For("profile.other"));
        await OpenAccountAsync(ownId, "SAVINGS");

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(ownId);

        var ownResponse = await client.GetAsync($"/api/customers/{ownId}/profile-with-accounts");
        await Assert.That(ownResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var ownBody = await ownResponse.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(ownBody.GetProperty("accounts").GetArrayLength()).IsEqualTo(1);

        var otherResponse = await client.GetAsync($"/api/customers/{otherId}/profile-with-accounts");
        await Assert.That(otherResponse.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
        await Assert.That(otherResponse.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await otherResponse.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/forbidden");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo($"/api/customers/{otherId}/profile-with-accounts");
    }

    private async Task<long> CreateCustomerAsync(string name, string email)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var response = await client.PostAsJsonAsync("/api/customers", new { name, email });
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }

    private async Task<long> OpenAccountAsync(long customerId, string type)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var response = await client.PostAsJsonAsync("/api/accounts", new { customerId, type });
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt64();
    }
}
