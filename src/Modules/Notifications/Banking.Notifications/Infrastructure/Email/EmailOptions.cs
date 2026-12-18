namespace Banking.Notifications.Infrastructure.Email;

internal sealed class EmailOptions
{
    public const string Section = "Notifications:Email";

    /// <summary>When true the simulated provider always fails (demonstrates the Failed record).</summary>
    public bool SimulateFailure { get; set; }
}
