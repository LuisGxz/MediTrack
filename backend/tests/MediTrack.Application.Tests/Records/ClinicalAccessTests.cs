using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Application.Prescriptions;
using MediTrack.Application.Records;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using MediTrack.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Tests.Records;

/// <summary>Stages audit entries directly on the same test DbContext (no HTTP context in tests).</summary>
file class TestAuditWriter(IAppDbContext db, IClock clock) : IAuditWriter
{
    public void Log(Actor actor, AuditAction action, string resourceType, Guid resourceId, Guid? patientProfileId) =>
        db.AccessAuditLogs.Add(new AccessAuditLog
        {
            UserId = actor.UserId,
            UserRole = actor.Role,
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            PatientProfileId = patientProfileId,
            OccurredAtUtc = clock.UtcNow
        });
}

public class ClinicalAccessTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 6, 12, 8, 0, 0, DateTimeKind.Utc);

    private readonly TestDb _db = new();
    private readonly RecordService _records;
    private readonly PrescriptionService _prescriptions;

    private readonly Guid _patientId;
    private readonly Actor _doctor;        // treats the patient
    private readonly Actor _otherDoctor;   // never treated the patient
    private readonly Actor _patient;
    private readonly Actor _otherPatient;
    private readonly Actor _admin;

    public ClinicalAccessTests()
    {
        var clock = new FixedClock(Now);
        var audit = new TestAuditWriter(_db.Context, clock);
        _records = new RecordService(_db.Context, audit, clock, new CreateRecordValidator());
        _prescriptions = new PrescriptionService(_db.Context, _records, audit, clock, new CreatePrescriptionValidator());

        var docUser = new User { Email = "d1@t.dev", FullName = "Dr. Walsh", PasswordHash = "x", Role = UserRole.Doctor };
        var docProfile = new DoctorProfile { UserId = docUser.Id, Specialty = "Cardiology", LicenseNumber = "L1" };
        var doc2User = new User { Email = "d2@t.dev", FullName = "Dr. Osei", PasswordHash = "x", Role = UserRole.Doctor };
        var doc2Profile = new DoctorProfile { UserId = doc2User.Id, Specialty = "Neurology", LicenseNumber = "L2" };
        var patUser = new User { Email = "p1@t.dev", FullName = "Maria Reyes", PasswordHash = "x", Role = UserRole.Patient };
        var patProfile = new PatientProfile { UserId = patUser.Id, PatientCode = "PT-20831", DateOfBirth = new DateOnly(1984, 2, 1) };
        var pat2User = new User { Email = "p2@t.dev", FullName = "Tom Albright", PasswordHash = "x", Role = UserRole.Patient };
        var pat2Profile = new PatientProfile { UserId = pat2User.Id, PatientCode = "PT-11111", DateOfBirth = new DateOnly(1988, 3, 2) };
        var adminUser = new User { Email = "a@t.dev", FullName = "Front Desk", PasswordHash = "x", Role = UserRole.Admin };

        _db.Context.Users.AddRange(docUser, doc2User, patUser, pat2User, adminUser);
        _db.Context.DoctorProfiles.AddRange(docProfile, doc2Profile);
        _db.Context.PatientProfiles.AddRange(patProfile, pat2Profile);

        // Dr. Walsh treats Maria (a past appointment links them)
        var past = new Appointment(patProfile.Id, docProfile.Id, Now.AddDays(-10), 30, "Check");
        past.Confirm();
        past.Complete();
        _db.Context.Appointments.Add(past);
        _db.Context.SaveChanges();

        _patientId = patProfile.Id;
        _doctor = new Actor(docUser.Id, UserRole.Doctor, docProfile.Id, null);
        _otherDoctor = new Actor(doc2User.Id, UserRole.Doctor, doc2Profile.Id, null);
        _patient = new Actor(patUser.Id, UserRole.Patient, null, patProfile.Id);
        _otherPatient = new Actor(pat2User.Id, UserRole.Patient, null, pat2Profile.Id);
        _admin = new Actor(adminUser.Id, UserRole.Admin, null, null);
    }

    public void Dispose() => _db.Dispose();

    private Task<RecordEntryDto> CreateRecord() =>
        _records.CreateAsync(_doctor, _patientId, new CreateRecordRequest(
            "Hypertension check", "BP stable.", "Hypertension",
            new VitalsDto(128, 82, 72, 67.5m, 98), null, null));

    [Fact]
    public async Task Doctor_CanCreateAndRead_AndItIsAudited()
    {
        await CreateRecord();
        var list = await _records.ListForPatientAsync(_doctor, _patientId);
        Assert.Single(list);

        var audit = await _db.Context.AccessAuditLogs.OrderBy(l => l.Id).ToListAsync();
        Assert.Contains(audit, l => l.Action == AuditAction.RecordCreated && l.PatientProfileId == _patientId);
        Assert.Contains(audit, l => l.Action == AuditAction.RecordViewed && l.UserId == _doctor.UserId);
    }

    [Fact]
    public async Task Admin_CannotReadClinicalData()
    {
        await CreateRecord();
        await Assert.ThrowsAsync<ForbiddenException>(() => _records.ListForPatientAsync(_admin, _patientId));
        await Assert.ThrowsAsync<ForbiddenException>(() => _prescriptions.ListForPatientAsync(_admin, _patientId));
    }

    [Fact]
    public async Task UntreatingDoctor_CannotReadOrWrite()
    {
        await CreateRecord();
        await Assert.ThrowsAsync<ForbiddenException>(() => _records.ListForPatientAsync(_otherDoctor, _patientId));
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _records.CreateAsync(_otherDoctor, _patientId, new CreateRecordRequest("x", "y", null, null, null, null)));
    }

    [Fact]
    public async Task Patient_ReadsOwnHistory_NotOthers()
    {
        await CreateRecord();
        var own = await _records.ListForPatientAsync(_patient, _patientId);
        Assert.Single(own);

        await Assert.ThrowsAsync<ForbiddenException>(() => _records.ListForPatientAsync(_otherPatient, _patientId));
    }

    [Fact]
    public async Task Patient_CannotWriteRecords()
    {
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            _records.CreateAsync(_patient, _patientId, new CreateRecordRequest("x", "y", null, null, null, null)));
    }

    [Fact]
    public async Task Prescription_FullFlow_CreateSign_Audited_ImmutableAfter()
    {
        var record = await CreateRecord();

        var rx = await _prescriptions.CreateAsync(_doctor, _patientId, new CreatePrescriptionRequest(
            record.Id, [new PrescriptionItemDto("Lisinopril", "10 mg", "1x day", 30, null)]));
        Assert.Equal("Draft", rx.Status);

        var signed = await _prescriptions.SignAsync(_doctor, rx.Id);
        Assert.Equal("Signed", signed.Status);
        Assert.NotNull(signed.SignedAtUtc);

        // Signing twice violates immutability
        await Assert.ThrowsAsync<DomainException>(() => _prescriptions.SignAsync(_doctor, rx.Id));

        var audit = await _db.Context.AccessAuditLogs.ToListAsync();
        Assert.Contains(audit, l => l.Action == AuditAction.PrescriptionCreated);
        Assert.Contains(audit, l => l.Action == AuditAction.PrescriptionSigned);
    }

    [Fact]
    public async Task Prescription_OnlyPrescribingDoctorSigns()
    {
        var record = await CreateRecord();
        var rx = await _prescriptions.CreateAsync(_doctor, _patientId, new CreatePrescriptionRequest(
            record.Id, [new PrescriptionItemDto("Sumatriptan", "50 mg", "as needed", null, null)]));

        await Assert.ThrowsAsync<ForbiddenException>(() => _prescriptions.SignAsync(_otherDoctor, rx.Id));
    }

    [Fact]
    public async Task AuditLog_IsAppendOnly()
    {
        await CreateRecord();
        var entry = await _db.Context.AccessAuditLogs.FirstAsync();

        _db.Context.AccessAuditLogs.Remove(entry);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.Context.SaveChangesAsync());
    }
}
