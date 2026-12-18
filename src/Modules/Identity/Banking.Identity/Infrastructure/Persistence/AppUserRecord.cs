using Banking.Identity.Domain;

namespace Banking.Identity.Infrastructure.Persistence;

internal sealed class AppUserRecord
{
    public long Id { get; set; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public Role Role { get; set; }
    public long? CustomerId { get; set; }
}
