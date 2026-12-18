using Banking.Identity.Core.Exceptions;
using Banking.Identity.Core.Ports.Out;

namespace Banking.Identity.UseCases.Login.Core;

/// <summary>Verifies credentials and issues a stateless token without storing a session.</summary>
internal sealed class LoginUseCase(IUserRepository users, IPasswordHasher passwords, ITokenIssuer tokens)
{
    public async Task<LoginResult> ExecuteAsync(LoginCommand command, CancellationToken cancellationToken)
    {
        var user = await users.FindByUsernameAsync(command.Username, cancellationToken);
        // Always run the comparison even when the user does not exist: same error and similar timing.
        var valid = passwords.Matches(command.Password, user?.PasswordHash);
        if (user is null || !valid)
        {
            throw new InvalidCredentialsException();
        }

        var token = tokens.Issue(user);
        return new LoginResult(token.Value, token.ExpiresAt);
    }
}
