namespace Banking.Customers.Infrastructure.Persistence;

/// <summary>Row of the customers table (EF Core). The domain never sees it.</summary>
internal sealed class CustomerRecord
{
    public const string EmailUniqueConstraint = "uk_customers_email";

    public long Id { get; set; }
    public required string Name { get; set; }
    public required string Email { get; set; }
    public string? PhotoReference { get; set; }
}
