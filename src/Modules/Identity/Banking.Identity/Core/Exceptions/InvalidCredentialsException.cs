using Banking.Shared.Errors;

namespace Banking.Identity.Core.Exceptions;

/// <summary>Same message whether the user does not exist or the password does not match.</summary>
internal sealed class InvalidCredentialsException() : UnauthorizedException("Usuario o contraseña incorrectos");
