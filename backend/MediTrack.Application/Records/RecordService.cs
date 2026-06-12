using FluentValidation;
using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Records;

public class CreateRecordValidator : AbstractValidator<CreateRecordRequest>
{
    public CreateRecordValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Notes).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.Diagnosis).MaximumLength(500);
        When(x => x.Vitals is not null, () =>
        {
            RuleFor(x => x.Vitals!.BpSystolic).InclusiveBetween(50, 300).When(x => x.Vitals!.BpSystolic.HasValue);
            RuleFor(x => x.Vitals!.BpDiastolic).InclusiveBetween(30, 200).When(x => x.Vitals!.BpDiastolic.HasValue);
            RuleFor(x => x.Vitals!.HeartRate).InclusiveBetween(20, 300).When(x => x.Vitals!.HeartRate.HasValue);
            RuleFor(x => x.Vitals!.WeightKg).InclusiveBetween(1, 500).When(x => x.Vitals!.WeightKg.HasValue);
            RuleFor(x => x.Vitals!.SpO2).InclusiveBetween(50, 100).When(x => x.Vitals!.SpO2.HasValue);
        });
    }
}

/// <summary>
/// Clinical records. Access rules (the project's RBAC differentiator):
/// - Doctor: read/write for patients they have appointments with.
/// - Patient: read-only on their own history.
/// - Admin: NO access to clinical content, ever.
/// Every access is written to the audit log.
/// </summary>
public class RecordService(IAppDbContext db, IAuditWriter audit, IClock clock, IValidator<CreateRecordRequest> validator)
{
    public async Task<List<RecordEntryDto>> ListForPatientAsync(Actor actor, Guid patientProfileId, CancellationToken ct = default)
    {
        await EnsureClinicalReadAccessAsync(actor, patientProfileId, ct);

        var entries = await db.MedicalRecordEntries
            .Include(r => r.Doctor!).ThenInclude(d => d.User)
            .Where(r => r.PatientProfileId == patientProfileId)
            .OrderByDescending(r => r.OccurredAtUtc)
            .AsNoTracking()
            .ToListAsync(ct);

        audit.Log(actor, AuditAction.RecordViewed, "MedicalRecord", patientProfileId, patientProfileId);
        await db.SaveChangesAsync(ct);

        return entries.Select(RecordEntryDto.From).ToList();
    }

    public async Task<RecordEntryDto> CreateAsync(Actor actor, Guid patientProfileId, CreateRecordRequest request, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        if (actor.Role != UserRole.Doctor || actor.DoctorProfileId is null)
            throw new ForbiddenException("Only doctors can write clinical records.");
        await EnsureDoctorTreatsPatientAsync(actor.DoctorProfileId.Value, patientProfileId, ct);

        if (request.AppointmentId is { } apptId)
        {
            var valid = await db.Appointments.AnyAsync(a =>
                a.Id == apptId && a.PatientProfileId == patientProfileId && a.DoctorProfileId == actor.DoctorProfileId, ct);
            if (!valid)
                throw new ConflictException("The appointment does not belong to this doctor/patient pair.");
        }

        var entry = new MedicalRecordEntry
        {
            PatientProfileId = patientProfileId,
            DoctorProfileId = actor.DoctorProfileId.Value,
            AppointmentId = request.AppointmentId,
            Title = request.Title.Trim(),
            Notes = request.Notes.Trim(),
            Diagnosis = request.Diagnosis?.Trim(),
            BpSystolic = request.Vitals?.BpSystolic,
            BpDiastolic = request.Vitals?.BpDiastolic,
            HeartRate = request.Vitals?.HeartRate,
            WeightKg = request.Vitals?.WeightKg,
            SpO2 = request.Vitals?.SpO2,
            OccurredAtUtc = request.OccurredAtUtc ?? clock.UtcNow
        };
        db.MedicalRecordEntries.Add(entry);

        audit.Log(actor, AuditAction.RecordCreated, "MedicalRecord", entry.Id, patientProfileId);
        await db.SaveChangesAsync(ct);

        var saved = await db.MedicalRecordEntries
            .Include(r => r.Doctor!).ThenInclude(d => d.User)
            .AsNoTracking()
            .FirstAsync(r => r.Id == entry.Id, ct);
        return RecordEntryDto.From(saved);
    }

    /// <summary>Shared guard: who may READ a patient's clinical data.</summary>
    internal async Task EnsureClinicalReadAccessAsync(Actor actor, Guid patientProfileId, CancellationToken ct)
    {
        if (!await db.PatientProfiles.AnyAsync(p => p.Id == patientProfileId, ct))
            throw new NotFoundException("Patient not found.");

        switch (actor.Role)
        {
            case UserRole.Admin:
                throw new ForbiddenException("Administrators cannot access clinical data.");
            case UserRole.Patient when actor.PatientProfileId != patientProfileId:
                throw new ForbiddenException("Patients can only view their own history.");
            case UserRole.Doctor:
                await EnsureDoctorTreatsPatientAsync(actor.DoctorProfileId!.Value, patientProfileId, ct);
                break;
        }
    }

    private async Task EnsureDoctorTreatsPatientAsync(Guid doctorProfileId, Guid patientProfileId, CancellationToken ct)
    {
        var treats = await db.Appointments.AnyAsync(a =>
            a.DoctorProfileId == doctorProfileId && a.PatientProfileId == patientProfileId, ct);
        if (!treats)
            throw new ForbiddenException("Doctors can only access records of patients they treat.");
    }
}
