using Banking.Shared.Errors;

namespace Banking.Accounts.Domain;

internal sealed class InsufficientFundsException()
    : BusinessRuleException("Fondos insuficientes en la cuenta de origen");
