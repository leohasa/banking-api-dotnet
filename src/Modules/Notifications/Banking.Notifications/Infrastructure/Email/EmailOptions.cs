namespace Banking.Notifications.Infrastructure.Email;

internal sealed class EmailOptions
{
    public const string Section = "Notifications:Email";

    /// <summary>When true the simulated provider always fails (demonstrates the Failed record).</summary>
    public bool SimulateFailure { get; set; }

    public string Host { get; set; } = "mailpit";
    public int Port { get; set; } = 1025;
    public string From { get; set; } = "banking@example.test";
}
