namespace Banking.Customers.Core.ReadModel;

internal sealed record CustomerDetails(long Id, string Name, string Email, string? PhotoReference);
