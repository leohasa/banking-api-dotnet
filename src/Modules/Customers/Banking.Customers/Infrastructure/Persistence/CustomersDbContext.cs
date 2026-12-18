using Banking.Customers.Core.Ports.Out;
using Banking.Shared.Infrastructure.Events;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Banking.Customers.Infrastructure.Persistence;

/// <summary>The schema is owned by the DbUp scripts; this model only maps it.</summary>
internal sealed class CustomersDbContext(DbContextOptions<CustomersDbContext> options, AfterCommitEvents afterCommit)
    : ModuleDbContext(options, afterCommit), ICustomersUnitOfWork
{
    public DbSet<CustomerRecord> Customers => Set<CustomerRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CustomerRecord>(customer =>
        {
            customer.ToTable("customers");
            customer.HasKey(c => c.Id);
            customer.Property(c => c.Id).HasColumnName("id").UseIdentityByDefaultColumn();
            customer.Property(c => c.Name).HasColumnName("name").HasMaxLength(120);
            customer.Property(c => c.Email).HasColumnName("email").HasMaxLength(254);
            customer.Property(c => c.PhotoReference).HasColumnName("photo_reference").HasMaxLength(200);
            customer.HasIndex(c => c.Email).IsUnique().HasDatabaseName(CustomerRecord.EmailUniqueConstraint);
        });
    }
}
