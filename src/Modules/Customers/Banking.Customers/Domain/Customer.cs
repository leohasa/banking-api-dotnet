namespace Banking.Customers.Domain;

/// <summary>Domain model: plain C#, no persistence attributes.</summary>
internal sealed class Customer(long? id, string name, string email, string? photoReference)
{
    public Customer(string name, string email) : this(null, name, email, null)
    {
    }

    public long? Id { get; } = id;
    public string Name { get; set; } = name;
    public string Email { get; set; } = email;
    public string? PhotoReference { get; set; } = photoReference;
}
