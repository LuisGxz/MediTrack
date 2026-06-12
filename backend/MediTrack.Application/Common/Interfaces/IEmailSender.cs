namespace MediTrack.Application.Common.Interfaces;

/// <summary>Email abstraction. The demo deployment uses a log-only implementation (documented trade-off).</summary>
public interface IEmailSender
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
