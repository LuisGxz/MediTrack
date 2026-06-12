using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Entities;

/// <summary>Recurring weekly availability block for a doctor. Free slots are always computed, never stored.</summary>
public class DoctorAvailability
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid DoctorProfileId { get; init; }
    public required DayOfWeek DayOfWeek { get; init; }
    public required TimeOnly StartTime { get; init; }
    public required TimeOnly EndTime { get; init; }

    public DoctorProfile? Doctor { get; init; }

    public void Validate()
    {
        if (EndTime <= StartTime)
            throw new DomainException("Availability end time must be after start time.");
    }
}
