using Banking.Shared.Errors;

namespace Banking.Composition.ProfileWithAccounts.Core;

internal sealed class CustomerNotFoundException() : NotFoundException("Cliente no encontrado");
