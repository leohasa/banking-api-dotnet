namespace Banking.Accounts.Contracts;

/// <summary>Public account summary exposed across modules; Type travels as text so the domain enum stays internal.</summary>
public sealed record AccountSummary(long Id, string Type, decimal Balance);
