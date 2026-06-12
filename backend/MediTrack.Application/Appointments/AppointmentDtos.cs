using MediTrack.Domain.Entities;

namespace MediTrack.Application.Appointments;

public record BookAppointmentRequest(Guid DoctorProfileId, DateTime StartUtc, string Reason, Guid? PatientProfileId = null);

public record CancelAppointmentRequest(string Reason);

public record RescheduleAppointmentRequest(DateTime NewStartUtc);

public record AppointmentDto(
    Guid Id,
    Guid PatientProfileId,
    string PatientName,
    string PatientCode,
    Guid DoctorProfileId,
    string DoctorName,
    string Specialty,
    DateTime ScheduledStartUtc,
    int DurationMinutes,
    string Status,
    string Reason,
    string? CancellationReason,
    DateTime? RescheduledFromUtc)
{
    public static AppointmentDto From(Appointment a) => new(
        a.Id,
        a.PatientProfileId,
        a.Patient?.User?.FullName ?? "",
        a.Patient?.PatientCode ?? "",
        a.DoctorProfileId,
        a.Doctor?.User?.FullName ?? "",
        a.Doctor?.Specialty ?? "",
        a.ScheduledStartUtc,
        a.DurationMinutes,
        a.Status.ToString(),
        a.Reason,
        a.CancellationReason,
        a.RescheduledFromUtc);
}

public record AppointmentQuery(
    DateTime? FromUtc,
    DateTime? ToUtc,
    string? Status,
    Guid? DoctorProfileId,
    int Page = 1,
    int PageSize = 20);
