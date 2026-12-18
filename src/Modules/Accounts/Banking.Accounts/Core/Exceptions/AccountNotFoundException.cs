using Banking.Shared.Errors;

namespace Banking.Accounts.Core.Exceptions;

internal sealed class AccountNotFoundException() : NotFoundException("Cuenta no encontrada");
