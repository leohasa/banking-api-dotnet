using System.Net.Http.Json;
using System.Text;
using Banking.Tests.Support;

namespace Banking.Tests.Accounts;

[ClassDataSource<AccountsApiFactory>(Shared = SharedType.PerTestSession)]
public class AccountInputProblemsTests(AccountsApiFactory api)
{
    [Test]
    [Arguments("/api/accounts", "{", false)]
    [Arguments("/api/accounts", "null", false)]
    [Arguments("/api/accounts", """{"customerId":800001,"type":"UNKNOWN"}""", false)]
    [Arguments("/api/transfers", """{"sourceAccountId":false}""", true)]
    [Arguments("/api/transfers", "null", true)]
    public async Task InvalidJsonReturnsTheMalformedBodyProblem(string route, string json, bool customer)
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = customer ? TestTokens.Customer(800001) : TestTokens.Teller();
        using var response = await client.PostAsync(route, new StringContent(json, Encoding.UTF8, "application/json"));
        var problem = await AccountOpeningTests.AssertProblemAsync(response, 400, "malformed-body");
        await Assert.That(problem.GetProperty("title").GetString()).IsEqualTo("Cuerpo de la petición inválido");
        await Assert.That(problem.GetProperty("detail").GetString())
            .IsEqualTo("El cuerpo no es un JSON válido o contiene valores no permitidos");
        await Assert.That(problem.TryGetProperty("errors", out _)).IsFalse();
    }

    [Test]
    [Arguments("/api/customers/no-id/accounts", "id")]
    [Arguments("/api/accounts/1/statement?from=invalid&to=2026-07-10", "from")]
    [Arguments("/api/accounts/1/statement?from=2026-07-10&to=07/10/2026", "to")]
    public async Task InvalidRouteAndDateParametersReturnTheParameterProblem(string route, string name)
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.GetAsync(route);
        var problem = await AccountOpeningTests.AssertProblemAsync(response, 400, "invalid-parameter");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo($"El parámetro '{name}' no tiene un valor válido");
    }

    [Test]
    [Arguments("/api/customers/-1/accounts")]
    [Arguments("/api/accounts/-1/statement?from=2026-07-10&to=2026-07-10")]
    public async Task NonPositiveIdentifiersReturnParameterValidationDetails(string route)
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.GetAsync(route);
        var problem = await AccountOpeningTests.AssertProblemAsync(response, 400, "validation");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("La petición tiene parámetros inválidos");
        var error = problem.GetProperty("errors")[0];
        await Assert.That(error.GetProperty("field").GetString()).IsEqualTo("id");
        await Assert.That(error.GetProperty("message").GetString()).IsEqualTo("El identificador debe ser positivo");
    }

    [Test]
    public async Task OpeningDoesNotBindTheAccountTypeFromTheQuery()
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.PostAsJsonAsync("/api/accounts?type=SAVINGS", new { customerId = 800002 });
        var problem = await AccountOpeningTests.AssertProblemAsync(response, 400, "validation");
        await Assert.That(problem.GetProperty("errors")[0].GetProperty("message").GetString())
            .IsEqualTo("El tipo de cuenta es obligatorio");
    }

    [Test]
    public async Task MissingStatementDateReturnsTheReferenceRequiredParameterProblem()
    {
        using var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var response = await client.GetAsync("/api/accounts/1/statement?to=2026-07-10");
        await Assert.That((int)response.StatusCode).IsEqualTo(400);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("about:blank");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Required parameter 'from' is not present.");
    }
}
