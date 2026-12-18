using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Banking.Api.Security;
using Banking.Tests.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TUnit.AspNetCore;

namespace Banking.Tests.Security;

[ClassDataSource<BankingApiFactory>(Shared = SharedType.PerTestSession)]
public class SecurityConfigurationTests(BankingApiFactory api)
{
    [Test]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("short-secret-31-bytes-123456789")]
    [Arguments("                                ")]
    public async Task RejectsMissingOrShortJwtSecretOnStartup(string invalidSecret)
    {
        await using var factory = new InvalidJwtSecretFactory(api.Database.ConnectionString, invalidSecret);

        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        await Assert.That(exception.Message).Contains("Jwt:Secret");
    }

    [Test]
    public async Task ConfiguresFallbackPolicyRequiringAuthenticatedUser()
    {
        var policies = api.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        var fallback = await policies.GetFallbackPolicyAsync();

        await Assert.That(fallback).IsNotNull();
        await Assert.That(fallback!.Requirements.OfType<DenyAnonymousAuthorizationRequirement>()).IsNotEmpty();
    }

    [Test]
    public async Task UnmarkedMinimalApiRouteRequiresAuthenticationViaFallbackPolicy()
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

        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/_test/unmarked", () => Results.Ok(new { ok = true }));
        await app.StartAsync();

        var client = app.GetTestClient();

        var unauthenticated = await client.GetAsync("/_test/unmarked");
        await Assert.That(unauthenticated.StatusCode).IsEqualTo(HttpStatusCode.Unauthorized);
        await Assert.That(unauthenticated.Headers.WwwAuthenticate.ToString()).IsEqualTo("Bearer");
        await Assert.That(unauthenticated.Content.Headers.ContentType?.MediaType).IsEqualTo("application/problem+json");
        var problem = await unauthenticated.Content.ReadFromJsonAsync<JsonElement>();
        await Assert.That(problem.GetProperty("type").GetString()).IsEqualTo("https://banking.example/problems/unauthorized");

        client.DefaultRequestHeaders.Authorization = TestTokens.Teller();
        var authenticated = await client.GetAsync("/_test/unmarked");
        await Assert.That(authenticated.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    [Arguments("/health/live")]
    [Arguments("/health/ready")]
    [Arguments("/openapi/v1.json")]
    [Arguments("/scalar/v1")]
    public async Task PublicOperationalAndDocsRoutesStayAnonymous(string path)
    {
        var client = api.CreateClient();

        var response = await client.GetAsync(path);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    private sealed class InvalidJwtSecretFactory(string connectionString, string jwtSecret)
        : TestWebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Banking"] = connectionString,
                ["Jwt:Secret"] = jwtSecret,
            }));
        }
    }
}
