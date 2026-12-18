using Banking.Identity.Domain;

namespace Banking.Identity.Core.Ports.Out;

internal interface IUserRepository
{
    Task<AppUser?> FindByUsernameAsync(string username, CancellationToken cancellationToken);
}
