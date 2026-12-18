using Banking.Shared.Errors;

namespace Banking.Customers.Core.Exceptions;

internal sealed class CustomerNotFoundException() : NotFoundException("Cliente no encontrado");
