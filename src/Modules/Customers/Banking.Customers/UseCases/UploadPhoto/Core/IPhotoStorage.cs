namespace Banking.Customers.UseCases.UploadPhoto.Core;

internal interface IPhotoStorage
{
    string Store(long customerId, string contentType, long size);
}
