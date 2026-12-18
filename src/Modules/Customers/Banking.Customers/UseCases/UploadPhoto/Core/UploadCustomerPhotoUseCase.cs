using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;

namespace Banking.Customers.UseCases.UploadPhoto.Core;

internal sealed record UploadCustomerPhotoCommand(long Id, string ContentType, long Size);
internal sealed record UploadCustomerPhotoResult(long Id, string Name, string Email, string PhotoReference);

internal sealed class UploadCustomerPhotoUseCase(
    ICustomerRepository customers, ICustomersUnitOfWork unitOfWork, IPhotoStorage storage)
{
    public const long MaxFileBytes = 2L * 1024 * 1024;

    public async Task<UploadCustomerPhotoResult> ExecuteAsync(UploadCustomerPhotoCommand command, CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(ct);
        var customer = await customers.FindForUpdateAsync(command.Id, ct) ?? throw new CustomerNotFoundException();
        if (command.Size <= 0 || command.Size > MaxFileBytes)
        {
            throw new InvalidCustomerPhotoException("Imagen vacia o superior a 2 MB");
        }

        if (command.ContentType is not ("image/png" or "image/jpeg"))
        {
            throw new InvalidCustomerPhotoException("Solo se aceptan PNG y JPEG");
        }

        var reference = storage.Store(command.Id, command.ContentType, command.Size);
        customer.PhotoReference = reference;
        var saved = await customers.SaveAsync(customer, ct);
        await transaction.CommitAsync(ct);
        return new UploadCustomerPhotoResult(saved.Id!.Value, saved.Name, saved.Email, reference);
    }
}
