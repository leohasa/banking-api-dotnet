namespace Banking.Identity.Domain;

/// <summary>User role: TELLER works at the counter; CUSTOMER operates only on their own resources.</summary>
internal enum Role
{
    Teller,
    Customer,
}
