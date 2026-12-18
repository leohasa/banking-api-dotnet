using Banking.Customers.UseCases.UploadPhoto.Core;
using Microsoft.Extensions.Logging;

namespace Banking.Customers.Infrastructure.Storage;

internal sealed class MockPhotoStorage(ILogger<MockPhotoStorage> logger) : IPhotoStorage
{
    public string Store(long customerId, string contentType, long size)
    {
        var reference = $"mock://customers/{customerId}/{Guid.NewGuid():D}";
        logger.LogInformation("Simulated photo upload for customer {CustomerId}: {ContentType}, {Size} bytes, {Reference}",
            customerId, contentType, size, reference);
        return reference;
    }
}
