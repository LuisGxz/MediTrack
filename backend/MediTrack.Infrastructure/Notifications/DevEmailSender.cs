using MediTrack.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace MediTrack.Infrastructure.Notifications;

/// <summary>Log-only email sender: the demo has no SMTP. Swap for a real sender (SendGrid/ACS) in production.</summary>
public class DevEmailSender(ILogger<DevEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("[EMAIL] to={To} subject={Subject} body={Body}", to, subject, body);
        return Task.CompletedTask;
    }
}
