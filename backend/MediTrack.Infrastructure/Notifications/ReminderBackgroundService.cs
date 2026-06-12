using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MediTrack.Infrastructure.Notifications;

/// <summary>
/// Scans every 15 minutes for confirmed appointments starting within the next 24h that have not
/// been reminded yet. ReminderSentAtUtc makes the scan idempotent across restarts and instances.
/// </summary>
public class ReminderBackgroundService(IServiceScopeFactory scopeFactory, ILogger<ReminderBackgroundService> logger)
    : BackgroundService
{
    private static readonly TimeSpan ScanInterval = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ReminderWindow = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SendDueRemindersAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Reminder scan failed; will retry next cycle.");
            }

            await Task.Delay(ScanInterval, stoppingToken);
        }
    }

    internal async Task SendDueRemindersAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MediTrackDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();

        var now = clock.UtcNow;
        var due = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .Where(a => a.Status == AppointmentStatus.Confirmed
                && a.ReminderSentAtUtc == null
                && a.ScheduledStartUtc > now
                && a.ScheduledStartUtc <= now.Add(ReminderWindow))
            .ToListAsync(ct);

        foreach (var appointment in due)
        {
            var patientUser = appointment.Patient!.User!;
            var when = appointment.ScheduledStartUtc.ToString("MMM d, HH:mm 'UTC'");

            db.Notifications.Add(new Notification
            {
                UserId = patientUser.Id,
                Type = NotificationType.AppointmentReminder,
                TitleEn = "Upcoming appointment",
                TitleEs = "Cita próxima",
                BodyEn = $"Reminder: your appointment with {appointment.Doctor!.User!.FullName} is at {when}.",
                BodyEs = $"Recordatorio: tu cita con {appointment.Doctor!.User!.FullName} es el {when}.",
                RelatedAppointmentId = appointment.Id
            });
            await email.SendAsync(patientUser.Email, "Appointment reminder",
                $"Your appointment with {appointment.Doctor!.User!.FullName} is at {when}.", ct);

            appointment.ReminderSentAtUtc = now;
        }

        if (due.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation("Sent {Count} appointment reminders.", due.Count);
        }
    }
}
