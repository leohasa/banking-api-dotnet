namespace Banking.Identity.Domain;

/// <summary>
/// User allowed to sign in. CustomerId exists only for the CUSTOMER role
/// (referenced by id without a cross-module foreign key).
/// </summary>
internal sealed record AppUser(long Id, string Username, string PasswordHash, Role Role, long? CustomerId)
{
    public override string ToString() => $"AppUser[id={Id}, username={Username}, role={Role}, customerId={CustomerId}]";
}
