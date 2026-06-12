using MediTrack.Domain.Enums;
using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Entities;

/// <summary>
/// Appointment lifecycle: Pending → Confirmed → Completed, with Cancelled and NoShow as terminal states.
/// All transitions are validated here; services must go through these methods.
/// </summary>
public class Appointment
{
    public static readonly TimeSpan MinNoticeBeforeReschedule = TimeSpan.FromHours(2);

    private Appointment()
    {
        Reason = null!;
    }

    public Appointment(Guid patientProfileId, Guid doctorProfileId, DateTime scheduledStartUtc, int durationMinutes, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("An appointment reason is required.");
        if (durationMinutes <= 0)
            throw new DomainException("Appointment duration must be positive.");

        PatientProfileId = patientProfileId;
        DoctorProfileId = doctorProfileId;
        ScheduledStartUtc = scheduledStartUtc;
        DurationMinutes = durationMinutes;
        Reason = reason.Trim();
    }

    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid PatientProfileId { get; private set; }
    public Guid DoctorProfileId { get; private set; }
    public DateTime ScheduledStartUtc { get; private set; }
    public int DurationMinutes { get; private set; }
    public AppointmentStatus Status { get; private set; } = AppointmentStatus.Pending;
    public string Reason { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTime? RescheduledFromUtc { get; private set; }
    public DateTime? ReminderSentAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;
    public byte[] RowVersion { get; init; } = [];

    public PatientProfile? Patient { get; init; }
    public DoctorProfile? Doctor { get; init; }

    public DateTime ScheduledEndUtc => ScheduledStartUtc.AddMinutes(DurationMinutes);

    public void Confirm()
    {
        if (Status != AppointmentStatus.Pending)
            throw new InvalidAppointmentTransitionException(Status, "confirm");
        Status = AppointmentStatus.Confirmed;
    }

    public void Complete()
    {
        if (Status != AppointmentStatus.Confirmed)
            throw new InvalidAppointmentTransitionException(Status, "complete");
        Status = AppointmentStatus.Completed;
    }

    public void Cancel(string reason, DateTime nowUtc)
    {
        if (Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new InvalidAppointmentTransitionException(Status, "cancel");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("A cancellation reason is required.");
        if (nowUtc >= ScheduledStartUtc)
            throw new DomainException("Appointments that already started cannot be cancelled.");
        Status = AppointmentStatus.Cancelled;
        CancellationReason = reason.Trim();
    }

    public void MarkNoShow(DateTime nowUtc)
    {
        if (Status != AppointmentStatus.Confirmed)
            throw new InvalidAppointmentTransitionException(Status, "mark as no-show");
        if (nowUtc < ScheduledStartUtc)
            throw new DomainException("Cannot mark as no-show before the scheduled start.");
        Status = AppointmentStatus.NoShow;
    }

    /// <summary>Moves the appointment to a new slot. Requires ≥2h notice; resets status to Pending for re-confirmation.</summary>
    public void Reschedule(DateTime newStartUtc, DateTime nowUtc)
    {
        if (Status is not (AppointmentStatus.Pending or AppointmentStatus.Confirmed))
            throw new InvalidAppointmentTransitionException(Status, "reschedule");
        if (nowUtc > ScheduledStartUtc - MinNoticeBeforeReschedule)
            throw new DomainException("Appointments can only be rescheduled at least 2 hours before the start.");
        if (newStartUtc <= nowUtc)
            throw new DomainException("The new appointment time must be in the future.");
        RescheduledFromUtc ??= ScheduledStartUtc;
        ScheduledStartUtc = newStartUtc;
        Status = AppointmentStatus.Pending;
        ReminderSentAtUtc = null;
    }

    public bool OverlapsWith(DateTime otherStartUtc, DateTime otherEndUtc) =>
        Status is not (AppointmentStatus.Cancelled or AppointmentStatus.NoShow)
        && ScheduledStartUtc < otherEndUtc
        && otherStartUtc < ScheduledEndUtc;
}
