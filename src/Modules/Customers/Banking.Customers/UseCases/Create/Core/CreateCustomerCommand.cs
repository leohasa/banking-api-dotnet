namespace Banking.Customers.UseCases.Create.Core;

internal sealed record CreateCustomerCommand(string Name, string Email);

internal sealed record CreateCustomerResult(long Id, string Name, string Email, string? PhotoReference);
