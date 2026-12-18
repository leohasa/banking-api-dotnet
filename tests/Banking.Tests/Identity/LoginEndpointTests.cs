using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Tests.Support;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Banking.Tests.Identity;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class LoginEndpointTests(BankingApiFactory api)
{
    [Test]
    public async Task LoginIssuesTellerTokenThatOpensProtectedEndpoint()
    {
        var username = UniqueUsername("cajero");
        await api.Database.InsertUserAsync(username, BCrypt.Net.BCrypt.HashPassword("Clave#Prueba1"), "TELLER", null);

        var client = api.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { username, password = "Clave#Prueba1" });

        await Assert.That(loginResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString();
        await Assert.That(token).IsNotNull().And.IsNotEmpty();
        await Assert.That(body.GetProperty("tokenType").GetString()).IsEqualTo("Bearer");
        await Assert.That(body.GetProperty("expiresIn").GetInt64()).IsGreaterThan(0);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var createResponse = await client.PostAsJsonAsync("/api/customers", new
        {
            name = "Cliente Desde Login",
            email = UniqueEmail.For("login.teller"),
        });

        await Assert.That(createResponse.StatusCode).IsEqualTo(HttpStatusCode.Created);
    }

    [Test]
    public async Task LoginIssuesCustomerTokenWithCustomerIdClaimAndRejectsTellerRoute()
    {
        var username = UniqueUsername("cliente");
        await api.Database.InsertUserAsync(username, BCrypt.Net.BCrypt.HashPassword("Clave#Prueba1"), "CUSTOMER", 42);

        var client = api.CreateClient();
        var loginResponse = await client.PostAsJsonAsync("/api/auth/login", new { username, password = "Clave#Prueba1" });

        await Assert.That(loginResponse.StatusCode).IsEqualTo(HttpStatusCode.OK);
        var body = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString()!;

        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);
        await Assert.That(jwt.Subject).IsEqualTo(username);
        await Assert.That(jwt.GetClaim("role").Value).IsEqualTo("CUSTOMER");
        await Assert.That(jwt.GetClaim("customer_id").Value).IsEqualTo("42");

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var forbidden = await client.PostAsJsonAsync("/api/customers", new
        {
            name = "Sin Permiso",
            email = UniqueEmail.For("login.customer"),
        });

        await Assert.That(forbidden.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
        await Assert.That(forbidden.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await forbidden.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/forbidden");
    }

    [Test]
    public async Task RejectsWrongPasswordWithProblemDetails()
    {
        var username = UniqueUsername("clave");
        await api.Database.InsertUserAsync(username, BCrypt.Net.BCrypt.HashPassword("Clave#Prueba1"), "TELLER", null);

        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username, password = "otra-clave" });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Usuario o contraseña incorrectos");
    }

    [Test]
    public async Task RejectsUnknownUserWithSameMessage()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new
        {
            username = UniqueUsername("noexiste"),
            password = "Clave#Prueba1",
        });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");
        await Assert.That(problem.GetProperty("detail").GetString()).IsEqualTo("Usuario o contraseña incorrectos");
    }

    [Test]
    public async Task RejectsBlankCredentialsWithValidationProblemDetails()
    {
        var response = await api.CreateClient().PostAsJsonAsync("/api/auth/login", new { username = " ", password = "" });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("status").GetInt32()).IsEqualTo(400);
        await Assert.That(problem.GetProperty("title").GetString()).IsEqualTo("Datos de entrada inválidos");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo("/api/auth/login");
        var errors = problem.GetProperty("errors").EnumerateArray()
            .Select(e => (Field: e.GetProperty("field").GetString()!, Message: e.GetProperty("message").GetString()!))
            .ToList();
        await Assert.That(errors).Contains(("username", "El usuario es obligatorio"));
        await Assert.That(errors).Contains(("password", "La contraseña es obligatoria"));
    }

    [Test]
    public async Task RejectsTamperedTokenWith401ProblemDetails()
    {
        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.PostAsJsonAsync("/api/customers", new
        {
            name = "Manipulado",
            email = UniqueEmail.For("tampered"),
        });

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(response.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo("/api/customers");
        await Assert.That(problem.TryGetProperty("traceId", out _)).IsTrue();
    }

    private static string UniqueUsername(string prefix) => $"{prefix}.{Guid.NewGuid():N}"[..24];
}
