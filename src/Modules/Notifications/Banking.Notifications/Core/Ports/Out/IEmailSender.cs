namespace Banking.Notifications.Core.Ports.Out;

/// <summary>Port: a contract defined by whoever needs it, not by the email provider.</summary>
internal interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken);
}
