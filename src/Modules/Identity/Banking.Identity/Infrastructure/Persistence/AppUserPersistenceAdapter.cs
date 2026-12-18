using Banking.Identity.Core.Ports.Out;
using Banking.Identity.Domain;
using Microsoft.EntityFrameworkCore;

namespace Banking.Identity.Infrastructure.Persistence;

internal sealed class AppUserPersistenceAdapter(IdentityDbContext db) : IUserRepository
{
    public async Task<AppUser?> FindByUsernameAsync(string username, CancellationToken cancellationToken)
    {
        var record = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
        return record is null ? null : AppUserPersistenceMapper.ToDomain(record);
    }
}
