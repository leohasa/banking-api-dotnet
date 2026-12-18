namespace Banking.Customers.Contracts;

/// <summary>Event: a past fact other modules may react to. Part of the module's public API.</summary>
public sealed record CustomerRegistered(long CustomerId, string Email);
