using Banking.Accounts.Contracts;
using Banking.Composition.ProfileWithAccounts.Core;
using Banking.Customers.Contracts;
using NSubstitute;

namespace Banking.Tests.Composition;

public class ProfileWithAccountsCompositionTests
{
    private readonly ICustomerLookup customers = Substitute.For<ICustomerLookup>();
    private readonly IAccountLookup accounts = Substitute.For<IAccountLookup>();
    private readonly ProfileWithAccountsComposition composition;

    public ProfileWithAccountsCompositionTests()
    {
        composition = new ProfileWithAccountsComposition(customers, accounts);
    }

    [Test]
    public async Task CombinesCustomerSummaryAndAccountSummaries()
    {
        var customer = new CustomerSummary(7, "Sofia Mendez", "sofia@example.test");
        IReadOnlyList<AccountSummary> summaries =
        [
            new(10, "CHECKING", 150.25m),
            new(11, "SAVINGS", 0m),
        ];
        customers.FindSummaryByIdAsync(7, Arg.Any<CancellationToken>()).Returns(customer);
        accounts.FindSummariesByCustomerIdAsync(7, Arg.Any<CancellationToken>()).Returns(summaries);

        var result = await composition.ExecuteAsync(new ProfileWithAccountsQuery(7), CancellationToken.None);

        await Assert.That(result.Customer).IsEqualTo(customer);
        await Assert.That(result.Accounts).IsEquivalentTo(summaries);
    }

    [Test]
    public async Task ThrowsNotFoundWithoutQueryingAccountsWhenCustomerIsMissing()
    {
        customers.FindSummaryByIdAsync(999, Arg.Any<CancellationToken>()).Returns((CustomerSummary?)null);

        var exception = await Assert.ThrowsAsync<CustomerNotFoundException>(() =>
            composition.ExecuteAsync(new ProfileWithAccountsQuery(999), CancellationToken.None));

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Message).IsEqualTo("Cliente no encontrado");
        await accounts.DidNotReceiveWithAnyArgs().FindSummariesByCustomerIdAsync(default, default);
    }
}
