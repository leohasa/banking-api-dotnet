using Banking.Shared.Errors;

namespace Banking.Customers.Core.Exceptions;

internal sealed class InvalidCustomerPhotoException(string message) : InvalidInputException(message);
