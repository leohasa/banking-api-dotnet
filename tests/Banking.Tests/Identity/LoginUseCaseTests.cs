using Banking.Identity.Core.Exceptions;
using Banking.Identity.Core.Ports.Out;
using Banking.Identity.Domain;
using Banking.Identity.UseCases.Login.Core;
using NSubstitute;

namespace Banking.Tests.Identity;

public class LoginUseCaseTests
{
    private readonly IUserRepository users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher passwords = Substitute.For<IPasswordHasher>();
    private readonly ITokenIssuer tokens = Substitute.For<ITokenIssuer>();
    private readonly LoginUseCase useCase;

    public LoginUseCaseTests()
    {
        useCase = new LoginUseCase(users, passwords, tokens);
    }

    [Test]
    public async Task IssuesTokenWhenCredentialsAreValid()
    {
        var user = new AppUser(1, "cajero", "$2a$10$hash", Role.Teller, null);
        var expiresAt = new DateTimeOffset(2026, 12, 18, 20, 0, 0, TimeSpan.Zero);
        users.FindByUsernameAsync("cajero", Arg.Any<CancellationToken>()).Returns(user);
        passwords.Matches("Clave#Prueba1", "$2a$10$hash").Returns(true);
        tokens.Issue(user).Returns(new IssuedToken("jwt-token", expiresAt));

        var result = await useCase.ExecuteAsync(new LoginCommand("cajero", "Clave#Prueba1"), CancellationToken.None);

        await Assert.That(result).IsEqualTo(new LoginResult("jwt-token", expiresAt));
        tokens.Received(1).Issue(user);
    }

    [Test]
    public async Task RejectsWrongPasswordWithoutIssuingToken()
    {
        var user = new AppUser(1, "cajero", "$2a$10$hash", Role.Teller, null);
        users.FindByUsernameAsync("cajero", Arg.Any<CancellationToken>()).Returns(user);
        passwords.Matches("otra-clave", "$2a$10$hash").Returns(false);

        var exception = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            useCase.ExecuteAsync(new LoginCommand("cajero", "otra-clave"), CancellationToken.None));

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Message).IsEqualTo("Usuario o contraseña incorrectos");
        tokens.DidNotReceive().Issue(Arg.Any<AppUser>());
    }

    [Test]
    public async Task RejectsUnknownUserAndStillRunsPasswordComparison()
    {
        users.FindByUsernameAsync("no.existe", Arg.Any<CancellationToken>()).Returns((AppUser?)null);
        passwords.Matches("Clave#Prueba1", null).Returns(false);

        var exception = await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            useCase.ExecuteAsync(new LoginCommand("no.existe", "Clave#Prueba1"), CancellationToken.None));

        await Assert.That(exception).IsNotNull();
        await Assert.That(exception!.Message).IsEqualTo("Usuario o contraseña incorrectos");
        passwords.Received(1).Matches("Clave#Prueba1", null);
        tokens.DidNotReceive().Issue(Arg.Any<AppUser>());
    }
}
