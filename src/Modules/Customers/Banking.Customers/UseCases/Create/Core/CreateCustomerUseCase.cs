using Banking.Customers.Contracts;
using Banking.Customers.Core;
using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Domain;
using Banking.Shared.Events;

namespace Banking.Customers.UseCases.Create.Core;

/// <summary>"Register customer": receives a command and returns a result, without knowing HTTP.</summary>
internal sealed class CreateCustomerUseCase(
    ICustomerRepository customers, ICustomersUnitOfWork unitOfWork, IEventPublisher events)
{
    public async Task<CreateCustomerResult> ExecuteAsync(CreateCustomerCommand command, CancellationToken cancellationToken)
    {
        var name = CustomerInputNormalizer.NormalizeName(command.Name);
        var email = CustomerInputNormalizer.NormalizeEmail(command.Email);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (await customers.ExistsByEmailAsync(email, cancellationToken))
        {
            throw new DuplicateCustomerEmailException(email);
        }

        var saved = await customers.SaveAsync(new Customer(name, email), cancellationToken);
        // The publisher does not know the subscribers; they run after the commit below.
        events.Publish(new CustomerRegistered(saved.Id!.Value, saved.Email));
        await transaction.CommitAsync(cancellationToken);

        return new CreateCustomerResult(saved.Id.Value, saved.Name, saved.Email, saved.PhotoReference);
    }
}
