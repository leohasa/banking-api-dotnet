using Banking.Customers.Contracts;
using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Domain;
using Banking.Customers.UseCases.Create.Core;
using Banking.Shared.Events;
using Banking.Shared.Persistence;
using NSubstitute;

namespace Banking.Tests.Customers;

/// <summary>Unit tests without a host: the ports are NSubstitute doubles.</summary>
public class CreateCustomerUseCaseTests
{
    private readonly ICustomerRepository customers = Substitute.For<ICustomerRepository>();
    private readonly ICustomersUnitOfWork unitOfWork = Substitute.For<ICustomersUnitOfWork>();
    private readonly ITransaction transaction = Substitute.For<ITransaction>();
    private readonly IEventPublisher events = Substitute.For<IEventPublisher>();
    private readonly CreateCustomerUseCase useCase;

    public CreateCustomerUseCaseTests()
    {
        unitOfWork.BeginTransactionAsync(Arg.Any<CancellationToken>()).Returns(transaction);
        customers.SaveAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>())
            .Returns(call => { var c = call.Arg<Customer>(); return new Customer(1, c.Name, c.Email, c.PhotoReference); });
        useCase = new CreateCustomerUseCase(customers, unitOfWork, events);
    }

    [Test]
    public async Task RegistersCustomerWithNormalizedEmailAndPublishesEvent()
    {
        var result = await useCase.ExecuteAsync(
            new CreateCustomerCommand("  Ana Lopez  ", "  ANA.LOPEZ@EXAMPLE.COM "), CancellationToken.None);

        await Assert.That(result).IsEqualTo(new CreateCustomerResult(1, "Ana Lopez", "ana.lopez@example.com", null));
        await customers.Received(1).SaveAsync(
            Arg.Is<Customer>(c => c.Name == "Ana Lopez" && c.Email == "ana.lopez@example.com"), Arg.Any<CancellationToken>());
        events.Received(1).Publish(new CustomerRegistered(1, "ana.lopez@example.com"));
        await transaction.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task RejectsDuplicateEmailWithoutSavingPublishingOrCommitting()
    {
        customers.ExistsByEmailAsync("bruno.diaz@example.com", Arg.Any<CancellationToken>()).Returns(true);

        await Assert.ThrowsAsync<DuplicateCustomerEmailException>(() => useCase.ExecuteAsync(
            new CreateCustomerCommand("Bruno Duplicado", "Bruno.Diaz@Example.com"), CancellationToken.None));

        await customers.DidNotReceive().SaveAsync(Arg.Any<Customer>(), Arg.Any<CancellationToken>());
        events.DidNotReceive().Publish(Arg.Any<object>());
        await transaction.DidNotReceive().CommitAsync(Arg.Any<CancellationToken>());
        await transaction.Received(1).DisposeAsync();
    }
}
