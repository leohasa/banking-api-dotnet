namespace Banking.Identity.UseCases.Login.Core;

internal sealed record LoginCommand(string Username, string Password)
{
    public override string ToString() => $"LoginCommand[username={Username}]";
}
