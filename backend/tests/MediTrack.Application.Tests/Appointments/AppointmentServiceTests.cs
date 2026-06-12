using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Doctors;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;

namespace MediTrack.Application.Tests.Appointments;

public class AppointmentServiceTests : IDisposable
{
    // Friday June 12, 2026, 08:00 UTC; appointments on Monday June 15.
    private static readonly DateTime Now = new(2026, 6, 12, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Monday = new(2026, 6, 15, 0, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _db = new();
    private readonly FixedClock _clock = new(Now);
    private readonly AppointmentService _sut;

    private readonly Guid _doctorId;
    private readonly Guid _patientId;
    private readonly Actor _patient;
    private readonly Actor _doctor;
    private readonly Actor _admin;
    private readonly Actor _otherPatient;

    public AppointmentServiceTests()
    {
        var doctorService = new DoctorService(_db.Context, _clock);
        _sut = new AppointmentService(_db.Context, doctorService, _clock, new BookAppointmentValidator());

        var doctorUser = new User { Email = "doc@t.dev", FullName = "Dr. Walsh", PasswordHash = "x", Role = UserRole.Doctor };
        var doctorProfile = new DoctorProfile { UserId = doctorUser.Id, Specialty = "Cardiology", LicenseNumber = "L1" };
        var patientUser = new User { Email = "pat@t.dev", FullName = "Maria Reyes", PasswordHash = "x", Role = UserRole.Patient };
        var patientProfile = new PatientProfile { UserId = patientUser.Id, PatientCode = "PT-20831", DateOfBirth = new DateOnly(1984, 2, 1) };
        var otherUser = new User { Email = "other@t.dev", FullName = "Tom Albright", PasswordHash = "x", Role = UserRole.Patient };
        var otherProfile = new PatientProfile { UserId = otherUser.Id, PatientCode = "PT-11111", DateOfBirth = new DateOnly(1990, 7, 9) };
        var adminUser = new User { Email = "adm@t.dev", FullName = "Admin", PasswordHash = "x", Role = UserRole.Admin };

        _db.Context.Users.AddRange(doctorUser, patientUser, otherUser, adminUser);
        _db.Context.DoctorProfiles.Add(doctorProfile);
        _db.Context.PatientProfiles.AddRange(patientProfile, otherProfile);
        _db.Context.DoctorAvailabilities.Add(new DoctorAvailability
        {
            DoctorProfileId = doctorProfile.Id,
            DayOfWeek = DayOfWeek.Monday,
            StartTime = new TimeOnly(9, 0),
            EndTime = new TimeOnly(12, 0)
        });
        _db.Context.SaveChanges();

        _doctorId = doctorProfile.Id;
        _patientId = patientProfile.Id;
        _patient = new Actor(patientUser.Id, UserRole.Patient, null, patientProfile.Id);
        _doctor = new Actor(doctorUser.Id, UserRole.Doctor, doctorProfile.Id, null);
        _admin = new Actor(adminUser.Id, UserRole.Admin, null, null);
        _otherPatient = new Actor(otherUser.Id, UserRole.Patient, null, otherProfile.Id);
    }

    public void Dispose() => _db.Dispose();

    private Task<AppointmentDto> BookAt(double hourUtc, Actor? actor = null) =>
        _sut.BookAsync(actor ?? _patient, new BookAppointmentRequest(_doctorId, Monday.AddHours(hourUtc), "Check-up"));

    [Fact]
    public async Task Book_ValidSlot_CreatesPendingAppointment()
    {
        var dto = await BookAt(9);
        Assert.Equal("Pending", dto.Status);
        Assert.Equal("Dr. Walsh", dto.DoctorName);
        Assert.Equal("Maria Reyes", dto.PatientName);
    }

    [Fact]
    public async Task Book_TakenSlot_Conflicts()
    {
        await BookAt(9);
        await Assert.ThrowsAsync<ConflictException>(() => BookAt(9, _otherPatient));
    }

    [Fact]
    public async Task Book_OutsideAvailability_Conflicts()
    {
        await Assert.ThrowsAsync<ConflictException>(() => BookAt(15));
    }

    [Fact]
    public async Task Book_AsDoctor_Forbidden()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() => BookAt(9, _doctor));
    }

    [Fact]
    public async Task Book_AdminWithoutPatient_Conflicts_WithPatient_Succeeds()
    {
        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.BookAsync(_admin, new BookAppointmentRequest(_doctorId, Monday.AddHours(9), "Check")));

        var dto = await _sut.BookAsync(_admin, new BookAppointmentRequest(_doctorId, Monday.AddHours(9), "Check", _patientId));
        Assert.Equal("PT-20831", dto.PatientCode);
    }

    [Fact]
    public async Task Confirm_AsDoctor_Works_AsPatient_Forbidden()
    {
        var dto = await BookAt(9);
        await Assert.ThrowsAsync<ForbiddenException>(() => _sut.ConfirmAsync(_patient, dto.Id));

        var confirmed = await _sut.ConfirmAsync(_doctor, dto.Id);
        Assert.Equal("Confirmed", confirmed.Status);
    }

    [Fact]
    public async Task Cancel_FreesTheSlot_ForRebooking()
    {
        var dto = await BookAt(9);
        await _sut.CancelAsync(_patient, dto.Id, new CancelAppointmentRequest("Cannot attend"));

        var again = await BookAt(9, _otherPatient);
        Assert.Equal("Pending", again.Status);
    }

    [Fact]
    public async Task Cancel_OthersAppointment_Forbidden()
    {
        var dto = await BookAt(9);
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _sut.CancelAsync(_otherPatient, dto.Id, new CancelAppointmentRequest("not mine")));
    }

    [Fact]
    public async Task Reschedule_ToFreeSlot_ResetsToPendingAndKeepsOriginal()
    {
        var dto = await BookAt(9);
        await _sut.ConfirmAsync(_doctor, dto.Id);

        var moved = await _sut.RescheduleAsync(_patient, dto.Id, new RescheduleAppointmentRequest(Monday.AddHours(10)));

        Assert.Equal("Pending", moved.Status);
        Assert.Equal(Monday.AddHours(10), moved.ScheduledStartUtc);
        Assert.Equal(Monday.AddHours(9), moved.RescheduledFromUtc);
    }

    [Fact]
    public async Task Reschedule_ToTakenSlot_Conflicts()
    {
        var first = await BookAt(9);
        await BookAt(10, _otherPatient);

        await Assert.ThrowsAsync<ConflictException>(() =>
            _sut.RescheduleAsync(_patient, first.Id, new RescheduleAppointmentRequest(Monday.AddHours(10))));
    }

    [Fact]
    public async Task List_PatientSeesOnlyOwn_DoctorSeesAgenda_AdminSeesAll()
    {
        await BookAt(9);
        await BookAt(10, _otherPatient);

        var mine = await _sut.ListAsync(_patient, new AppointmentQuery(null, null, null, null));
        var agenda = await _sut.ListAsync(_doctor, new AppointmentQuery(null, null, null, null));
        var all = await _sut.ListAsync(_admin, new AppointmentQuery(null, null, null, null));

        Assert.Single(mine.Items);
        Assert.Equal(2, agenda.Items.Count);
        Assert.Equal(2, all.Total);
    }

    [Fact]
    public async Task List_FiltersByStatus_AndPaginates()
    {
        var a = await BookAt(9);
        await BookAt(10, _otherPatient);
        await _sut.ConfirmAsync(_doctor, a.Id);

        var confirmed = await _sut.ListAsync(_admin, new AppointmentQuery(null, null, "Confirmed", null));
        Assert.Single(confirmed.Items);

        var page = await _sut.ListAsync(_admin, new AppointmentQuery(null, null, null, null, Page: 2, PageSize: 1));
        Assert.Single(page.Items);
        Assert.Equal(2, page.Total);
    }

    [Fact]
    public async Task Complete_OnlyFromConfirmed()
    {
        var dto = await BookAt(9);
        await Assert.ThrowsAsync<MediTrack.Domain.Exceptions.InvalidAppointmentTransitionException>(
            () => _sut.CompleteAsync(_doctor, dto.Id));

        await _sut.ConfirmAsync(_doctor, dto.Id);
        var done = await _sut.CompleteAsync(_doctor, dto.Id);
        Assert.Equal("Completed", done.Status);
    }
}
