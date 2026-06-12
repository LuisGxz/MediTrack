using MediTrack.Application.Doctors;
using MediTrack.Domain.Entities;

namespace MediTrack.Application.Tests.Appointments;

public class SlotCalculatorTests
{
    // Monday June 15, 2026
    private static readonly DateTime Monday = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = Monday.AddDays(-1);

    private static DoctorProfile Doctor(int slotMinutes = 30) => new()
    {
        UserId = Guid.NewGuid(),
        Specialty = "Cardiology",
        LicenseNumber = "LIC-1",
        SlotMinutes = slotMinutes
    };

    private static DoctorAvailability MondayMorning(Guid doctorId) => new()
    {
        DoctorProfileId = doctorId,
        DayOfWeek = DayOfWeek.Monday,
        StartTime = new TimeOnly(9, 0),
        EndTime = new TimeOnly(11, 0)
    };

    [Fact]
    public void EmptySchedule_YieldsAllSlotsInBlock()
    {
        var doctor = Doctor();
        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [], Monday, Monday.AddDays(1), Now);

        // 9:00–11:00 at 30 min = 4 slots
        Assert.Equal(4, slots.Count);
        Assert.Equal(Monday.AddHours(9), slots[0].StartUtc);
        Assert.Equal(Monday.AddHours(10.5), slots[3].StartUtc);
    }

    [Fact]
    public void BookedAppointment_RemovesItsSlot()
    {
        var doctor = Doctor();
        var booked = new Appointment(Guid.NewGuid(), doctor.Id, Monday.AddHours(9.5), 30, "x");

        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [booked], Monday, Monday.AddDays(1), Now);

        Assert.Equal(3, slots.Count);
        Assert.DoesNotContain(slots, s => s.StartUtc == Monday.AddHours(9.5));
    }

    [Fact]
    public void CancelledAppointment_FreesItsSlot()
    {
        var doctor = Doctor();
        var cancelled = new Appointment(Guid.NewGuid(), doctor.Id, Monday.AddHours(9.5), 30, "x");
        cancelled.Cancel("freed", Now);

        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [cancelled], Monday, Monday.AddDays(1), Now);

        Assert.Equal(4, slots.Count);
    }

    [Fact]
    public void PastSlots_AreExcluded()
    {
        var doctor = Doctor();
        // "now" is Monday 10:00 → only 10:00 and 10:30 remain
        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [], Monday, Monday.AddDays(1), Monday.AddHours(10));

        Assert.Equal(2, slots.Count);
        Assert.All(slots, s => Assert.True(s.StartUtc >= Monday.AddHours(10)));
    }

    [Fact]
    public void DaysWithoutAvailability_YieldNoSlots()
    {
        var doctor = Doctor();
        var tuesday = Monday.AddDays(1);
        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [], tuesday, tuesday.AddDays(1), Now);

        Assert.Empty(slots);
    }

    [Fact]
    public void SlotThatWouldExceedBlockEnd_IsNotOffered()
    {
        var doctor = Doctor(slotMinutes: 45);
        // 9:00–11:00 at 45 min → 9:00 and 9:45 only (10:30+45 > 11:00)
        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id)], [], Monday, Monday.AddDays(1), Now);

        Assert.Equal(2, slots.Count);
        Assert.All(slots, s => Assert.Equal(45, s.DurationMinutes));
    }

    [Fact]
    public void MultipleBlocksSameDay_AllProduceSlots()
    {
        var doctor = Doctor();
        var afternoon = new DoctorAvailability
        {
            DoctorProfileId = doctor.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(14, 0),
            EndTime = new TimeOnly(15, 0)
        };

        var slots = SlotCalculator.GetFreeSlots(
            doctor, [MondayMorning(doctor.Id), afternoon], [], Monday, Monday.AddDays(1), Now);

        Assert.Equal(6, slots.Count);
    }
}
