using Banking.Customers.Core;
using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;

namespace Banking.Customers.UseCases.Edit.Core;

internal sealed record EditCustomerCommand(long Id, string Name, string Email);
internal sealed record EditCustomerResult(long Id, string Name, string Email);

internal sealed class EditCustomerUseCase(ICustomerRepository customers, ICustomersUnitOfWork unitOfWork)
{
    public async Task<EditCustomerResult> ExecuteAsync(EditCustomerCommand command, CancellationToken ct)
    {
        var name = CustomerInputNormalizer.NormalizeName(command.Name);
        var email = CustomerInputNormalizer.NormalizeEmail(command.Email);

        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        var customer = await customers.FindForUpdateAsync(command.Id, ct) ?? throw new CustomerNotFoundException();
        if (email != customer.Email && await customers.ExistsByEmailAsync(email, ct))
        {
            throw new DuplicateCustomerEmailException(email);
        }

        customer.Name = name;
        customer.Email = email;
        var saved = await customers.SaveAsync(customer, ct);
        await transaction.CommitAsync(ct);
        return new EditCustomerResult(saved.Id!.Value, saved.Name, saved.Email);
    }
}
