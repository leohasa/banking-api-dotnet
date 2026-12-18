using Banking.Shared.Errors;

namespace Banking.Customers.Core.Exceptions;

internal sealed class DuplicateCustomerEmailException(string email)
    : ConflictException($"El correo ya esta registrado: {email}");
