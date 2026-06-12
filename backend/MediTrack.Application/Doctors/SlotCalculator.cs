using MediTrack.Domain.Entities;

namespace MediTrack.Application.Doctors;

/// <summary>
/// Computes free booking slots: weekly availability minus active (non-cancelled) appointments.
/// Slots are never persisted; this is the single source of truth for "is this time bookable".
/// All inputs and outputs are UTC.
/// </summary>
public static class SlotCalculator
{
    public static List<SlotDto> GetFreeSlots(
        DoctorProfile doctor,
        IReadOnlyCollection<DoctorAvailability> availability,
        IReadOnlyCollection<Appointment> existingAppointments,
        DateTime fromUtc,
        DateTime toUtc,
        DateTime nowUtc)
    {
        var slots = new List<SlotDto>();
        var slotLength = TimeSpan.FromMinutes(doctor.SlotMinutes);

        for (var day = fromUtc.Date; day <= toUtc.Date; day = day.AddDays(1))
        {
            foreach (var block in availability.Where(a => a.DayOfWeek == day.DayOfWeek))
            {
                var cursor = day.Add(block.StartTime.ToTimeSpan());
                var blockEnd = day.Add(block.EndTime.ToTimeSpan());

                while (cursor + slotLength <= blockEnd)
                {
                    var slotEnd = cursor + slotLength;
                    var isFree = cursor >= nowUtc
                        && cursor >= fromUtc
                        && slotEnd <= toUtc
                        && !existingAppointments.Any(a => a.OverlapsWith(cursor, slotEnd));

                    if (isFree)
                        slots.Add(new SlotDto(DateTime.SpecifyKind(cursor, DateTimeKind.Utc), doctor.SlotMinutes));

                    cursor = slotEnd;
                }
            }
        }

        return slots.OrderBy(s => s.StartUtc).ToList();
    }
}
