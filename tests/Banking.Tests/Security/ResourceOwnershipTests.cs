using System.Security.Claims;
using Banking.Shared.Infrastructure.Security;
using NSubstitute;

namespace Banking.Tests.Security;

public class ResourceOwnershipTests
{
    private readonly IAccountOwnershipLookup accountLookup = Substitute.For<IAccountOwnershipLookup>();
    private readonly ResourceOwnership ownership;

    public ResourceOwnershipTests()
    {
        ownership = new ResourceOwnership(accountLookup);
    }

    [Test]
    public async Task IdentifiesTellerRole()
    {
        var teller = Principal("TELLER");
        var customer = Principal("CUSTOMER", customerId: "42");
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity([new Claim("role", "TELLER")]));

        await Assert.That(ownership.IsTeller(teller)).IsTrue();
        await Assert.That(ownership.IsTeller(customer)).IsFalse();
        await Assert.That(ownership.IsTeller(anonymous)).IsFalse();
        await Assert.That(ownership.IsTeller(null)).IsFalse();
    }

    [Test]
    public async Task CustomerOwnsOnlyMatchingCustomerId()
    {
        var customer = Principal("CUSTOMER", customerId: "42");

        await Assert.That(ownership.OwnsCustomer(customer, 42)).IsTrue();
        await Assert.That(ownership.OwnsCustomer(customer, "42")).IsTrue();
        await Assert.That(ownership.OwnsCustomer(customer, 99)).IsFalse();
        await Assert.That(ownership.OwnsCustomer(customer, "99")).IsFalse();
        await Assert.That(ownership.OwnsCustomer(customer, "not-a-number")).IsFalse();
        await Assert.That(ownership.OwnsCustomer(customer, (string?)null)).IsFalse();
    }

    [Test]
    public async Task RejectsCustomerOwnershipWhenRoleOrClaimIsMissingOrInvalid()
    {
        var tellerWithCustomerId = Principal("TELLER", customerId: "42");
        var customerWithoutClaim = Principal("CUSTOMER");
        var customerWithBadClaim = Principal("CUSTOMER", customerId: "abc");

        await Assert.That(ownership.OwnsCustomer(tellerWithCustomerId, 42)).IsFalse();
        await Assert.That(ownership.OwnsCustomer(customerWithoutClaim, 42)).IsFalse();
        await Assert.That(ownership.OwnsCustomer(customerWithBadClaim, 42)).IsFalse();
    }

    [Test]
    public async Task CanAccessCustomerAllowsTellerOrMatchingCustomerOnly()
    {
        var teller = Principal("TELLER");
        var customer = Principal("CUSTOMER", customerId: "42");

        await Assert.That(ownership.CanAccessCustomer(teller, "99")).IsTrue();
        await Assert.That(ownership.CanAccessCustomer(customer, "42")).IsTrue();
        await Assert.That(ownership.CanAccessCustomer(customer, "99")).IsFalse();
    }

    [Test]
    public async Task OwnsAccountDelegatesToLookupForAuthenticatedCustomer()
    {
        var customer = Principal("CUSTOMER", customerId: "42");
        accountLookup.CustomerOwnsAccountAsync(42, 7, Arg.Any<CancellationToken>()).Returns(true);
        accountLookup.CustomerOwnsAccountAsync(42, 8, Arg.Any<CancellationToken>()).Returns(false);

        await Assert.That(await ownership.OwnsAccountAsync(customer, 7, CancellationToken.None)).IsTrue();
        await Assert.That(await ownership.OwnsAccountAsync(customer, "7", CancellationToken.None)).IsTrue();
        await Assert.That(await ownership.OwnsAccountAsync(customer, 8, CancellationToken.None)).IsFalse();
        await Assert.That(await ownership.OwnsAccountAsync(customer, "abc", CancellationToken.None)).IsFalse();
    }

    [Test]
    public async Task CanAccessAccountAllowsTellerWithoutQueryingLookup()
    {
        var teller = Principal("TELLER");

        await Assert.That(await ownership.CanAccessAccountAsync(teller, 7, CancellationToken.None)).IsTrue();
        await Assert.That(await ownership.CanAccessAccountAsync(teller, "7", CancellationToken.None)).IsTrue();
        await accountLookup.DidNotReceiveWithAnyArgs().CustomerOwnsAccountAsync(default, default, default);
    }

    [Test]
    public async Task FailsClosedWhenAccountLookupIsNotRegistered()
    {
        var noLookupOwnership = new ResourceOwnership();
        var customer = Principal("CUSTOMER", customerId: "42");

        await Assert.That(await noLookupOwnership.OwnsAccountAsync(customer, 7, CancellationToken.None)).IsFalse();
    }

    private static ClaimsPrincipal Principal(string role, string? customerId = null)
    {
        var claims = new List<Claim>
        {
            new("sub", "user.test"),
            new("role", role),
        };
        if (customerId is not null)
        {
            claims.Add(new Claim("customer_id", customerId));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer", "sub", "role"));
    }
}
