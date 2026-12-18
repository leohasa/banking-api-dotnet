using Banking.Shared.Errors;

namespace Banking.Accounts.Core.Exceptions;

internal sealed class CustomerNotFoundException() : NotFoundException("Cliente no encontrado");
