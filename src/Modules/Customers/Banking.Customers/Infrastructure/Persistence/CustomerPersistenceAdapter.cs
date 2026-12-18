using Banking.Customers.Core.Exceptions;
using Banking.Customers.Core.Ports.Out;
using Banking.Customers.Domain;
using Banking.Shared.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Banking.Customers.Infrastructure.Persistence;

/// <summary>Output adapter: implements the port with EF Core.</summary>
internal sealed class CustomerPersistenceAdapter(CustomersDbContext db) : ICustomerRepository
{
    public async Task<Customer> SaveAsync(Customer customer, CancellationToken cancellationToken)
    {
        var record = CustomerPersistenceMapper.ToRecord(customer);
        if (record.Id == 0)
        {
            db.Customers.Add(record);
        }
        else
        {
            db.Customers.Update(record);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation(CustomerRecord.EmailUniqueConstraint))
        {
            // Only the email uniqueness is translated; another violation stays a generic conflict.
            throw new DuplicateCustomerEmailException(customer.Email);
        }
        finally
        {
            db.Entry(record).State = EntityState.Detached;   // the next save maps a fresh record
        }

        return CustomerPersistenceMapper.ToDomain(record);
    }

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) =>
        db.Customers.AnyAsync(c => c.Email == email, cancellationToken);
}
