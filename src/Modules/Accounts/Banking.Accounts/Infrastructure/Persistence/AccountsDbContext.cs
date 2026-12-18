using Banking.Accounts.Core.Ports.Out;
using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Banking.Accounts.Infrastructure.Persistence;

internal sealed class AccountsDbContext(DbContextOptions<AccountsDbContext> options, AfterCommitEvents events)
    : ModuleDbContext(options, events), IAccountsUnitOfWork
{
    public DbSet<AccountRecord> Accounts => Set<AccountRecord>();
    public DbSet<MovementRecord> Movements => Set<MovementRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountRecord>(account =>
        {
            account.ToTable("accounts");
            account.HasKey(a => a.Id);
            account.Property(a => a.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            account.Property(a => a.CustomerId).HasColumnName("customer_id");
            account.Property(a => a.Type).HasColumnName("account_type").HasConversion<string>().HasMaxLength(20);
            account.Property(a => a.Balance).HasColumnName("balance").HasPrecision(19, 2);
            account.HasIndex(a => a.CustomerId).HasDatabaseName("ix_accounts_customer_id");
        });

        modelBuilder.Entity<MovementRecord>(movement =>
        {
            movement.ToTable("movements");
            movement.HasKey(m => m.Id);
            movement.Property(m => m.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            movement.Property(m => m.TransferId).HasColumnName("transfer_id");
            movement.Property(m => m.AccountId).HasColumnName("account_id");
            movement.Property(m => m.Type).HasColumnName("movement_type").HasConversion<string>().HasMaxLength(10);
            movement.Property(m => m.Amount).HasColumnName("amount").HasPrecision(19, 2);
            movement.Property(m => m.OccurredAt).HasColumnName("occurred_at");
            movement.HasIndex(m => new { m.AccountId, m.OccurredAt }).HasDatabaseName("ix_movements_account_occurred");
        });
    }
}
