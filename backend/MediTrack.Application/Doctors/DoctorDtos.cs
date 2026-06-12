using MediTrack.Domain.Entities;

namespace MediTrack.Application.Doctors;

public record DoctorDto(Guid Id, string FullName, string Specialty, string? Bio, int SlotMinutes, bool IsActive)
{
    public static DoctorDto From(DoctorProfile profile) => new(
        profile.Id, profile.User?.FullName ?? "", profile.Specialty, profile.Bio, profile.SlotMinutes, profile.IsActive);
}

public record AvailabilityBlockDto(DayOfWeek DayOfWeek, string StartTime, string EndTime)
{
    public static AvailabilityBlockDto From(DoctorAvailability a) =>
        new(a.DayOfWeek, a.StartTime.ToString("HH:mm"), a.EndTime.ToString("HH:mm"));
}

public record SetAvailabilityRequest(List<AvailabilityBlockDto> Blocks);

public record SlotDto(DateTime StartUtc, int DurationMinutes);
