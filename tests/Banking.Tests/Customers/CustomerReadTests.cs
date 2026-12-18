using System.Net;
using System.Text.Json;
using Banking.Tests.Support;

namespace Banking.Tests.Customers;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class CustomerReadTests(BankingApiFactory api)
{
    [Test]
    public async Task DetailReturnsRegisteredCustomerToTellerAndOwner()
    {
        using var client = api.CreateClient();
        var email = UniqueEmail.For("detail");
        var id = await CustomerTestRequests.CreateAsync(client, "Detail Customer", email);
        foreach (var token in new[] { TestTokens.Teller(), TestTokens.Customer(id) })
        {
            client.DefaultRequestHeaders.Authorization = token;
            using var response = await client.GetAsync($"/api/customers/{id}");
            var body = await CustomerTestRequests.BodyAsync(response, HttpStatusCode.OK);
            await Assert.That(body.GetProperty("id").GetInt64()).IsEqualTo(id);
            await Assert.That(body.GetProperty("name").GetString()).IsEqualTo("Detail Customer");
            await Assert.That(body.GetProperty("email").GetString()).IsEqualTo(email);
            await Assert.That(body.GetProperty("photoReference").ValueKind).IsEqualTo(JsonValueKind.Null);
        }
    }

    [Test]
    public async Task DetailDeniesAnonymousAndNonOwnerBeforeLookingUpTheRow()
    {
        using var client = api.CreateClient();
        var id = await CustomerTestRequests.CreateAsync(client, "Private Customer", UniqueEmail.For("private"));
        var path = $"/api/customers/{id}";
        client.DefaultRequestHeaders.Authorization = null;
        using var anonymous = await client.GetAsync(path);
        await CustomerTestRequests.ProblemAsync(anonymous, HttpStatusCode.Unauthorized, "unauthorized", path);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(id + 1);
        using var other = await client.GetAsync(path);
        await CustomerTestRequests.ProblemAsync(other, HttpStatusCode.Forbidden, "forbidden", path);

        const string missing = "/api/customers/9223372036854775807";
        using var concealed = await client.GetAsync(missing);
        await CustomerTestRequests.ProblemAsync(concealed, HttpStatusCode.Forbidden, "forbidden", missing);

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var notFound = await client.GetAsync(missing);
        await CustomerTestRequests.ProblemAsync(notFound, HttpStatusCode.NotFound, "not-found", missing, "Cliente no encontrado");

        const string invalid = "/api/customers/0";
        using var badId = await client.GetAsync(invalid);
        var problem = await CustomerTestRequests.ProblemAsync(badId, HttpStatusCode.BadRequest, "validation", invalid);
        await Assert.That(problem.GetProperty("errors")[0].GetProperty("message").GetString())
            .IsEqualTo("El identificador debe ser positivo");
    }

    [Test]
    public async Task DetailUsesTheSameRouteIdForOwnershipAndForReading()
    {
        using var client = api.CreateClient();
        var own = await CustomerTestRequests.CreateAsync(client, "Own Customer", UniqueEmail.For("own"));
        var other = await CustomerTestRequests.CreateAsync(client, "Other Customer", UniqueEmail.For("other"));
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(own);

        using var response = await client.GetAsync($"/api/customers/{own}?id={other}");
        var body = await CustomerTestRequests.BodyAsync(response, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("id").GetInt64()).IsEqualTo(own);

        var path = $"/api/customers/{other}";
        using var denied = await client.GetAsync($"{path}?id={own}");
        await CustomerTestRequests.ProblemAsync(denied, HttpStatusCode.Forbidden, "forbidden", path);
    }

    [Test]
    public async Task ListFiltersLiteralNamesAndPaginatesWithStableTies()
    {
        using var client = api.CreateClient();
        var marker = $"{Guid.NewGuid():N}%_";
        var earlier = await CustomerTestRequests.CreateAsync(client, $"{marker} Alpha", UniqueEmail.For("earlier"));
        var later = await CustomerTestRequests.CreateAsync(client, $"{marker} Alpha", UniqueEmail.For("later"));
        var zeta = await CustomerTestRequests.CreateAsync(client, $"{marker} Zeta", UniqueEmail.For("zeta"));
        await CustomerTestRequests.CreateAsync(client, $"{marker[..^2]}XX Alpha", UniqueEmail.For("wildcard"));
        var filter = Uri.EscapeDataString($"  {marker.ToUpperInvariant()}  ");

        using var defaults = await client.GetAsync($"/api/customers?name={filter}");
        var body = await CustomerTestRequests.BodyAsync(defaults, HttpStatusCode.OK);
        await Assert.That(Ids(body)).IsEquivalentTo([earlier, later, zeta]);
        await Assert.That(Ids(body)[0]).IsEqualTo(earlier);
        await Assert.That(Ids(body)[1]).IsEqualTo(later);
        await Assert.That(Ids(body)[2]).IsEqualTo(zeta);
        await Assert.That(body.GetProperty("page").GetProperty("size").GetInt32()).IsEqualTo(20);

        using var unfiltered = await client.GetAsync("/api/customers?sort=id,desc");
        body = await CustomerTestRequests.BodyAsync(unfiltered, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("page").GetProperty("totalElements").GetInt64()).IsGreaterThanOrEqualTo(4L);

        using var page = await client.GetAsync($"/api/customers?name={filter}&sort=name,desc&page=1&size=1");
        body = await CustomerTestRequests.BodyAsync(page, HttpStatusCode.OK);
        await Assert.That(Ids(body)).IsEquivalentTo([earlier]);
        var metadata = body.GetProperty("page");
        await Assert.That(metadata.GetProperty("size").GetInt32()).IsEqualTo(1);
        await Assert.That(metadata.GetProperty("number").GetInt32()).IsEqualTo(1);
        await Assert.That(metadata.GetProperty("totalElements").GetInt64()).IsEqualTo(3L);
        await Assert.That(metadata.GetProperty("totalPages").GetInt32()).IsEqualTo(3);

        using var beyond = await client.GetAsync($"/api/customers?name={filter}&sort=id,desc&page=2147483647&size=100");
        body = await CustomerTestRequests.BodyAsync(beyond, HttpStatusCode.OK);
        await Assert.That(body.GetProperty("content").GetArrayLength()).IsEqualTo(0);
        await Assert.That(body.GetProperty("page").GetProperty("totalElements").GetInt64()).IsEqualTo(3L);
    }

    [Test]
    public async Task ListRequiresTellerAndValidPageOptions()
    {
        using var client = api.CreateClient();
        const string path = "/api/customers";
        using var anonymous = await client.GetAsync(path);
        await CustomerTestRequests.ProblemAsync(anonymous, HttpStatusCode.Unauthorized, "unauthorized", path);
        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(1);
        using var customer = await client.GetAsync(path);
        await CustomerTestRequests.ProblemAsync(customer, HttpStatusCode.Forbidden, "forbidden", path);

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        using var invalid = await client.GetAsync($"{path}?page=-1&size=101&sort=email,desc");
        var problem = await CustomerTestRequests.ProblemAsync(invalid, HttpStatusCode.BadRequest, "validation", path);
        var errors = problem.GetProperty("errors").EnumerateArray().ToDictionary(
            error => error.GetProperty("field").GetString()!, error => error.GetProperty("message").GetString());
        await Assert.That(errors["page"]).IsEqualTo("La página debe ser 0 o mayor");
        await Assert.That(errors["size"]).IsEqualTo("El tamaño de página debe ser como máximo 100");
        await Assert.That(errors["sort"])
            .IsEqualTo("El orden debe ser id o name, seguido de asc o desc (por ejemplo, name,asc)");
    }

    private static long[] Ids(JsonElement body) =>
        body.GetProperty("content").EnumerateArray().Select(row => row.GetProperty("id").GetInt64()).ToArray();
}
