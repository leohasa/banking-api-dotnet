namespace Banking.Identity.UseCases.Login.Core;

internal sealed record LoginResult(string AccessToken, DateTimeOffset ExpiresAt);
