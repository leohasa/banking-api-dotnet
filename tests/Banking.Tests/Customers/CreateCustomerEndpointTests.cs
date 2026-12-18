using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Customers;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class CreateCustomerEndpointTests(BankingApiFactory api)
{
    [Test]
    public async Task CreatesCustomerAndSendsWelcomeEmailAfterCommit()
    {
        var email = UniqueEmail.For("ana.lopez");

        var response = await PostAsync(new { name = "  Ana Lopez  ", email = $"  {email.ToUpperInvariant()} " }, TestTokens.Teller());

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = body.GetProperty("id").GetInt64();
        await Assert.That(response.Headers.Location?.ToString()).IsEqualTo($"/api/customers/{id}");
        await Assert.That(body.GetProperty("name").GetString()).IsEqualTo("Ana Lopez");
        await Assert.That(body.GetProperty("email").GetString()).IsEqualTo(email);
        await Assert.That(body.GetProperty("photoReference").ValueKind).IsEqualTo(JsonValueKind.Null);
        await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEquivalentTo(["ENVIADA/1"]);
    }

    [Test]
    public async Task RejectsInvalidCustomer()
    {
        var response = await PostAsync(new { name = "", email = "no-es-correo" }, TestTokens.Teller());

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("status").GetInt32()).IsEqualTo(400);
        await Assert.That(problem.GetProperty("title").GetString()).IsEqualTo("Datos de entrada inválidos");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo("/api/customers");
        var errors = problem.GetProperty("errors").EnumerateArray()
            .Select(e => (Field: e.GetProperty("field").GetString()!, Message: e.GetProperty("message").GetString()!))
            .ToList();
        await Assert.That(errors.Select(e => e.Field).Distinct()).IsEquivalentTo(["name", "email"]);
        await Assert.That(errors).Contains(("email", "El correo no tiene un formato válido"));
    }

    [Test]
    public async Task RejectsDuplicateEmailAndDoesNotNotifyTwice()
    {
        var email = UniqueEmail.For("bruno.diaz");
        await PostAsync(new { name = "Bruno Diaz", email }, TestTokens.Teller());

        var response = await PostAsync(new { name = "Bruno Duplicado", email = email.ToUpperInvariant() }, TestTokens.Teller());

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Conflict);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/conflict");
        await Assert.That(problem.GetProperty("status").GetInt32()).IsEqualTo(409);
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo($"El correo ya esta registrado: {email}");
        await Assert.That(await api.Database.CountCustomersAsync(email)).IsEqualTo(1);
        await Assert.That(await api.Database.NotificationsAsync(email, "BIENVENIDA")).IsEquivalentTo(["ENVIADA/1"]);
    }

    [Test]
    public async Task RequiresToken() =>
        await AssertUnauthorizedAsync(await PostAsync(new { name = "Sin Token", email = UniqueEmail.For("sin.token") }, token: null));

    [Test]
    public async Task RejectsTokenSignedWithAnotherKey()
    {
        var response = await PostAsync(new { name = "Falso", email = UniqueEmail.For("falso") }, TestTokens.SignedWithAnotherKey());

        await AssertUnauthorizedAsync(response);
    }

    [Test]
    public async Task RejectsExpiredToken()
    {
        var response = await PostAsync(new { name = "Vencido", email = UniqueEmail.For("vencido") }, TestTokens.Expired());

        await AssertUnauthorizedAsync(response);
    }

    [Test]
    public async Task RejectsTokenFromAnotherIssuer()
    {
        var response = await PostAsync(new { name = "Emisor", email = UniqueEmail.For("emisor") }, TestTokens.FromAnotherIssuer());

        await AssertUnauthorizedAsync(response);
    }

    [Test]
    public async Task RejectsTokenSignedWithAnotherAlgorithm()
    {
        var response = await PostAsync(new { name = "Algoritmo", email = UniqueEmail.For("algoritmo") }, TestTokens.SignedWithHs512());

        await AssertUnauthorizedAsync(response);
    }

    [Test]
    public async Task RejectsCustomerRole()
    {
        var email = UniqueEmail.For("cliente");

        var response = await PostAsync(new { name = "Cliente", email }, TestTokens.Customer(1));

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/forbidden");
        await Assert.That(await api.Database.CountCustomersAsync(email)).IsEqualTo(0);
    }

    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response)
    {
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(response.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");
    }

    private async Task<HttpResponseMessage> PostAsync(object body, System.Net.Http.Headers.AuthenticationHeaderValue? token)
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = token;
        return await client.PostAsJsonAsync("/api/customers", body);
    }
}
