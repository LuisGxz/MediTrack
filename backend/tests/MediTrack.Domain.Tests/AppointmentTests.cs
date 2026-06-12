using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Tests;

public class AppointmentTests
{
    private static readonly DateTime Now = new(2026, 6, 12, 10, 0, 0, DateTimeKind.Utc);

    private static Appointment Create(DateTime? startUtc = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), startUtc ?? Now.AddDays(1), 30, "Quarterly check");

    [Fact]
    public void NewAppointment_StartsPending()
    {
        Assert.Equal(AppointmentStatus.Pending, Create().Status);
    }

    [Fact]
    public void Confirm_FromPending_Succeeds()
    {
        var appt = Create();
        appt.Confirm();
        Assert.Equal(AppointmentStatus.Confirmed, appt.Status);
    }

    [Theory]
    [InlineData(AppointmentStatus.Completed)]
    [InlineData(AppointmentStatus.Cancelled)]
    [InlineData(AppointmentStatus.NoShow)]
    public void Confirm_FromTerminalStates_Throws(AppointmentStatus terminal)
    {
        var appt = CreateInStatus(terminal);
        Assert.Throws<InvalidAppointmentTransitionException>(appt.Confirm);
    }

    [Fact]
    public void Complete_FromConfirmed_Succeeds()
    {
        var appt = Create();
        appt.Confirm();
        appt.Complete();
        Assert.Equal(AppointmentStatus.Completed, appt.Status);
    }

    [Fact]
    public void Complete_FromPending_Throws()
    {
        Assert.Throws<InvalidAppointmentTransitionException>(Create().Complete);
    }

    [Fact]
    public void Cancel_BeforeStart_WithReason_Succeeds()
    {
        var appt = Create();
        appt.Cancel("Patient request", Now);
        Assert.Equal(AppointmentStatus.Cancelled, appt.Status);
        Assert.Equal("Patient request", appt.CancellationReason);
    }

    [Fact]
    public void Cancel_WithoutReason_Throws()
    {
        Assert.Throws<DomainException>(() => Create().Cancel("  ", Now));
    }

    [Fact]
    public void Cancel_AfterStart_Throws()
    {
        var appt = Create(startUtc: Now.AddMinutes(-10));
        Assert.Throws<DomainException>(() => appt.Cancel("Too late", Now));
    }

    [Fact]
    public void Cancel_AlreadyCancelled_Throws()
    {
        var appt = Create();
        appt.Cancel("First", Now);
        Assert.Throws<InvalidAppointmentTransitionException>(() => appt.Cancel("Second", Now));
    }

    [Fact]
    public void MarkNoShow_ConfirmedAndPastStart_Succeeds()
    {
        var appt = Create(startUtc: Now.AddMinutes(-30));
        appt.Confirm();
        appt.MarkNoShow(Now);
        Assert.Equal(AppointmentStatus.NoShow, appt.Status);
    }

    [Fact]
    public void MarkNoShow_BeforeStart_Throws()
    {
        var appt = Create();
        appt.Confirm();
        Assert.Throws<DomainException>(() => appt.MarkNoShow(Now));
    }

    [Fact]
    public void MarkNoShow_Pending_Throws()
    {
        var appt = Create(startUtc: Now.AddMinutes(-30));
        Assert.Throws<InvalidAppointmentTransitionException>(() => appt.MarkNoShow(Now));
    }

    [Fact]
    public void Reschedule_WithEnoughNotice_MovesAndResetsToPending()
    {
        var original = Now.AddDays(1);
        var newStart = Now.AddDays(2);
        var appt = Create(startUtc: original);
        appt.Confirm();

        appt.Reschedule(newStart, Now);

        Assert.Equal(AppointmentStatus.Pending, appt.Status);
        Assert.Equal(newStart, appt.ScheduledStartUtc);
        Assert.Equal(original, appt.RescheduledFromUtc);
    }

    [Fact]
    public void Reschedule_KeepsOriginalDate_AfterMultipleMoves()
    {
        var original = Now.AddDays(1);
        var appt = Create(startUtc: original);
        appt.Reschedule(Now.AddDays(2), Now);
        appt.Reschedule(Now.AddDays(3), Now);
        Assert.Equal(original, appt.RescheduledFromUtc);
    }

    [Fact]
    public void Reschedule_WithLessThanTwoHoursNotice_Throws()
    {
        var appt = Create(startUtc: Now.AddMinutes(90));
        Assert.Throws<DomainException>(() => appt.Reschedule(Now.AddDays(1), Now));
    }

    [Fact]
    public void Reschedule_ToThePast_Throws()
    {
        var appt = Create();
        Assert.Throws<DomainException>(() => appt.Reschedule(Now.AddHours(-1), Now));
    }

    [Fact]
    public void Reschedule_Cancelled_Throws()
    {
        var appt = Create();
        appt.Cancel("reason", Now);
        Assert.Throws<InvalidAppointmentTransitionException>(() => appt.Reschedule(Now.AddDays(2), Now));
    }

    [Fact]
    public void Reschedule_ClearsReminderFlag()
    {
        var appt = Create();
        appt.ReminderSentAtUtc = Now;
        appt.Reschedule(Now.AddDays(2), Now);
        Assert.Null(appt.ReminderSentAtUtc);
    }

    [Theory]
    [InlineData(0, 30, true)]    // identical slot
    [InlineData(15, 45, true)]   // partial overlap
    [InlineData(30, 60, false)]  // adjacent after (end-exclusive)
    [InlineData(-30, 0, false)]  // adjacent before
    public void OverlapsWith_DetectsCollisions(int otherStartOffsetMin, int otherEndOffsetMin, bool expected)
    {
        var start = Now.AddDays(1);
        var appt = Create(startUtc: start);
        var overlaps = appt.OverlapsWith(start.AddMinutes(otherStartOffsetMin), start.AddMinutes(otherEndOffsetMin));
        Assert.Equal(expected, overlaps);
    }

    [Fact]
    public void OverlapsWith_CancelledAppointment_NeverOverlaps()
    {
        var start = Now.AddDays(1);
        var appt = Create(startUtc: start);
        appt.Cancel("freed slot", Now);
        Assert.False(appt.OverlapsWith(start, start.AddMinutes(30)));
    }

    private static Appointment CreateInStatus(AppointmentStatus status)
    {
        var appt = Create(startUtc: Now.AddDays(1));
        switch (status)
        {
            case AppointmentStatus.Confirmed:
                appt.Confirm();
                break;
            case AppointmentStatus.Completed:
                appt.Confirm();
                appt.Complete();
                break;
            case AppointmentStatus.Cancelled:
                appt.Cancel("test", Now);
                break;
            case AppointmentStatus.NoShow:
                appt = Create(startUtc: Now.AddMinutes(-30));
                appt.Confirm();
                appt.MarkNoShow(Now);
                break;
        }
        return appt;
    }
}
