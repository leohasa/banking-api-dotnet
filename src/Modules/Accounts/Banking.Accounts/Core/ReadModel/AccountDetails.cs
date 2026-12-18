namespace Banking.Accounts.Core.ReadModel;

internal sealed record AccountDetails(long Id, long CustomerId, string Type, decimal Balance);
