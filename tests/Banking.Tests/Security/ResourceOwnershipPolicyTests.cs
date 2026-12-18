using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Api.Security;
using Banking.Shared.Infrastructure.Security;
using Banking.Tests.Support;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace Banking.Tests.Security;

public class ResourceOwnershipPolicyTests
{
    [Test]
    public async Task TellerOrCustomerOwnerAllowsTellerAndOwnerAndForbidsOtherCustomer()
    {
        await using var app = await CreateHostAsync();
        var client = app.GetTestClient();

        var unauthenticated = await client.GetAsync("/_test/customers/42");
        await Assert.That(unauthenticated.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var asTeller = await client.GetAsync("/_test/customers/42");
        await Assert.That(asTeller.StatusCode).IsEqualTo(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(42);
        var asOwner = await client.GetAsync("/_test/customers/42");
        await Assert.That(asOwner.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var asIntruder = await client.GetAsync("/_test/customers/99");
        await AssertForbiddenProblemAsync(asIntruder, "/_test/customers/99");
    }

    [Test]
    public async Task TellerOrAccountOwnerAllowsTellerAndAccountOwnerAndForbidsOtherCustomer()
    {
        var lookup = Substitute.For<IAccountOwnershipLookup>();
        lookup.CustomerOwnsAccountAsync(42, 7, Arg.Any<CancellationToken>()).Returns(true);
        lookup.CustomerOwnsAccountAsync(42, 8, Arg.Any<CancellationToken>()).Returns(false);

        await using var app = await CreateHostAsync(lookup);
        var client = app.GetTestClient();

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var asTeller = await client.GetAsync("/_test/accounts/8/statement");
        await Assert.That(asTeller.StatusCode).IsEqualTo(HttpStatusCode.OK);

        client.DefaultRequestHeaders.Authorization = TestTokens.Customer(42);
        var asOwner = await client.GetAsync("/_test/accounts/7/statement");
        await Assert.That(asOwner.StatusCode).IsEqualTo(HttpStatusCode.OK);

        var asIntruder = await client.GetAsync("/_test/accounts/8/statement");
        await AssertForbiddenProblemAsync(asIntruder, "/_test/accounts/8/statement");
    }

    private static async Task AssertForbiddenProblemAsync(HttpResponseMessage response, string instance)
    {
        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.Forbidden);
        await Assert.That(response.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/forbidden");
        await Assert.That(problem.GetProperty("instance").GetString()).IsEqualTo(instance);
    }

    private static async Task<WebApplication> CreateHostAsync(IAccountOwnershipLookup? lookup = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = BankingApiFactory.JwtSecret,
        });
        builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
            context.ProblemDetails.Instance ??= context.HttpContext.Request.Path);
        builder.Services.AddBankingSecurity();
        if (lookup is not null)
        {
            builder.Services.AddScoped(_ => lookup);
        }

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/_test/customers/{id}", () => Results.Ok())
            .RequireAuthorization(AuthorizationPolicies.TellerOrCustomerOwner);
        app.MapGet("/_test/accounts/{id}/statement", () => Results.Ok())
            .RequireAuthorization(AuthorizationPolicies.TellerOrAccountOwner);
        await app.StartAsync();
        return app;
    }
}
