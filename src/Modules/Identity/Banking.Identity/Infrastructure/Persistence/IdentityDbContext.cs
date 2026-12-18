using Banking.Identity.Domain;
using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Banking.Identity.Infrastructure.Persistence;

/// <summary>The schema is owned by the DbUp scripts; this model only maps it.</summary>
internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options, AfterCommitEvents afterCommit)
    : ModuleDbContext(options, afterCommit)
{
    public DbSet<AppUserRecord> Users => Set<AppUserRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUserRecord>(user =>
        {
            user.ToTable("app_users");
            user.HasKey(u => u.Id);
            user.Property(u => u.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            user.Property(u => u.Username).HasColumnName("username").HasMaxLength(50);
            user.Property(u => u.PasswordHash).HasColumnName("password_hash").HasMaxLength(100);
            user.Property(u => u.Role).HasColumnName("role").HasMaxLength(10)
                .HasConversion(r => RoleColumn.ToColumn(r), v => RoleColumn.FromColumn(v));
            user.Property(u => u.CustomerId).HasColumnName("customer_id");
            user.HasIndex(u => u.Username).IsUnique().HasDatabaseName("uq_app_users_username");
        });
    }

    private static class RoleColumn
    {
        public static string ToColumn(Role role) => role switch
        {
            Role.Teller => "TELLER",
            Role.Customer => "CUSTOMER",
            _ => throw new ArgumentOutOfRangeException(nameof(role), role, null),
        };

        public static Role FromColumn(string value) => value switch
        {
            "TELLER" => Role.Teller,
            "CUSTOMER" => Role.Customer,
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, null),
        };
    }
}
