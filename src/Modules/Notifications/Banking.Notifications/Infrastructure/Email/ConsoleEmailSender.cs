using Banking.Notifications.Core.Ports.Out;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Banking.Notifications.Infrastructure.Email;

/// <summary>Secondary adapter: simulates the email provider by writing to the log.</summary>
internal sealed class ConsoleEmailSender(IOptions<EmailOptions> options, ILogger<ConsoleEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken cancellationToken)
    {
        if (options.Value.SimulateFailure)
        {
            throw new InvalidOperationException("Email provider unavailable (simulated)");
        }
        // Neither the body nor the full address go to the log: they are personal data.
        logger.LogInformation("[SIMULATED EMAIL] {Subject} to {Recipient}", subject, RecipientMask.Mask(to));
        return Task.CompletedTask;
    }
}
