using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Notifications;

public record NotificationDto(Guid Id, string Type, string TitleEn, string TitleEs, string BodyEn, string BodyEs, bool IsRead, Guid? RelatedAppointmentId, DateTime CreatedAtUtc)
{
    public static NotificationDto From(Notification n) =>
        new(n.Id, n.Type.ToString(), n.TitleEn, n.TitleEs, n.BodyEn, n.BodyEs, n.IsRead, n.RelatedAppointmentId, n.CreatedAtUtc);
}

public class NotificationService(IAppDbContext db)
{
    public async Task<List<NotificationDto>> ListAsync(Guid userId, CancellationToken ct = default) =>
        (await db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(50)
            .AsNoTracking()
            .ToListAsync(ct))
        .Select(NotificationDto.From)
        .ToList();

    public async Task MarkReadAsync(Guid userId, Guid notificationId, CancellationToken ct = default)
    {
        var notification = await db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.UserId == userId, ct);
        if (notification is null)
            return; // idempotent; not found or not mine → no-op

        notification.MarkRead();
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Stages (does not save) an appointment-lifecycle notification for both patient and doctor users.</summary>
    public static IEnumerable<Notification> ForAppointmentEvent(
        NotificationType type, Appointment appointment, Guid patientUserId, Guid doctorUserId,
        string patientName, string doctorName)
    {
        var when = appointment.ScheduledStartUtc.ToString("MMM d, HH:mm 'UTC'");
        var (titleEn, titleEs) = type switch
        {
            NotificationType.AppointmentConfirmed => ("Appointment confirmed", "Cita confirmada"),
            NotificationType.AppointmentCancelled => ("Appointment cancelled", "Cita cancelada"),
            NotificationType.AppointmentRescheduled => ("Appointment rescheduled", "Cita reprogramada"),
            NotificationType.AppointmentReminder => ("Upcoming appointment", "Cita próxima"),
            _ => ("Update", "Actualización")
        };

        yield return new Notification
        {
            UserId = patientUserId,
            Type = type,
            TitleEn = titleEn,
            TitleEs = titleEs,
            BodyEn = $"Your appointment with {doctorName} ({when}).",
            BodyEs = $"Tu cita con {doctorName} ({when}).",
            RelatedAppointmentId = appointment.Id
        };
        yield return new Notification
        {
            UserId = doctorUserId,
            Type = type,
            TitleEn = titleEn,
            TitleEs = titleEs,
            BodyEn = $"Appointment with {patientName} ({when}).",
            BodyEs = $"Cita con {patientName} ({when}).",
            RelatedAppointmentId = appointment.Id
        };
    }
}
