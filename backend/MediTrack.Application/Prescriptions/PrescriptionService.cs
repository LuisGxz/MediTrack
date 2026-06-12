using FluentValidation;
using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Application.Records;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Prescriptions;

public class CreatePrescriptionValidator : AbstractValidator<CreatePrescriptionRequest>
{
    public CreatePrescriptionValidator()
    {
        RuleFor(x => x.MedicalRecordEntryId).NotEmpty();
        RuleFor(x => x.Items).NotEmpty().WithMessage("A prescription needs at least one item.");
        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.DrugName).NotEmpty().MaximumLength(150);
            item.RuleFor(i => i.Dose).NotEmpty().MaximumLength(50);
            item.RuleFor(i => i.Frequency).NotEmpty().MaximumLength(100);
            item.RuleFor(i => i.DurationDays).GreaterThan(0).When(i => i.DurationDays.HasValue);
            item.RuleFor(i => i.Instructions).MaximumLength(500);
        });
    }
}

/// <summary>Prescriptions: created Draft by the treating doctor, signed (immutable) by the same doctor. Audited like records.</summary>
public class PrescriptionService(
    IAppDbContext db,
    RecordService records,
    IAuditWriter audit,
    IClock clock,
    IValidator<CreatePrescriptionRequest> validator)
{
    public async Task<List<PrescriptionDto>> ListForPatientAsync(Actor actor, Guid patientProfileId, CancellationToken ct = default)
    {
        await records.EnsureClinicalReadAccessAsync(actor, patientProfileId, ct);

        var items = await db.Prescriptions
            .Include(p => p.Patient!).ThenInclude(pt => pt.User)
            .Include(p => p.Doctor!).ThenInclude(d => d.User)
            .Where(p => p.PatientProfileId == patientProfileId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .AsNoTracking()
            .ToListAsync(ct);

        audit.Log(actor, AuditAction.PrescriptionViewed, "Prescription", patientProfileId, patientProfileId);
        await db.SaveChangesAsync(ct);

        return items.Select(PrescriptionDto.From).ToList();
    }

    public async Task<PrescriptionDto> CreateAsync(Actor actor, Guid patientProfileId, CreatePrescriptionRequest request, CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        if (actor.Role != UserRole.Doctor || actor.DoctorProfileId is null)
            throw new ForbiddenException("Only doctors can create prescriptions.");

        var entry = await db.MedicalRecordEntries.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == request.MedicalRecordEntryId, ct)
            ?? throw new NotFoundException("Medical record entry not found.");

        if (entry.PatientProfileId != patientProfileId)
            throw new ConflictException("The record entry does not belong to this patient.");
        if (entry.DoctorProfileId != actor.DoctorProfileId)
            throw new ForbiddenException("Doctors can only prescribe on their own consultations.");

        var prescription = new Prescription
        {
            MedicalRecordEntryId = entry.Id,
            PatientProfileId = patientProfileId,
            DoctorProfileId = actor.DoctorProfileId.Value
        };
        foreach (var item in request.Items)
            prescription.AddItem(new PrescriptionItem
            {
                PrescriptionId = prescription.Id,
                DrugName = item.DrugName.Trim(),
                Dose = item.Dose.Trim(),
                Frequency = item.Frequency.Trim(),
                DurationDays = item.DurationDays,
                Instructions = item.Instructions?.Trim()
            });

        db.Prescriptions.Add(prescription);
        audit.Log(actor, AuditAction.PrescriptionCreated, "Prescription", prescription.Id, patientProfileId);
        await db.SaveChangesAsync(ct);

        return await GetAsync(prescription.Id, ct);
    }

    public async Task<PrescriptionDto> SignAsync(Actor actor, Guid prescriptionId, CancellationToken ct = default)
    {
        var prescription = await db.Prescriptions
            .FirstOrDefaultAsync(p => p.Id == prescriptionId, ct)
            ?? throw new NotFoundException("Prescription not found.");

        if (actor.Role != UserRole.Doctor || prescription.DoctorProfileId != actor.DoctorProfileId)
            throw new ForbiddenException("Only the prescribing doctor can sign.");

        prescription.Sign(clock.UtcNow);
        audit.Log(actor, AuditAction.PrescriptionSigned, "Prescription", prescription.Id, prescription.PatientProfileId);
        await db.SaveChangesAsync(ct);

        return await GetAsync(prescriptionId, ct);
    }

    public async Task<int> CountDraftsForDoctorAsync(Guid doctorProfileId, CancellationToken ct = default) =>
        await db.Prescriptions.CountAsync(p => p.DoctorProfileId == doctorProfileId && p.Status == PrescriptionStatus.Draft, ct);

    private async Task<PrescriptionDto> GetAsync(Guid id, CancellationToken ct) =>
        PrescriptionDto.From(await db.Prescriptions
            .Include(p => p.Patient!).ThenInclude(pt => pt.User)
            .Include(p => p.Doctor!).ThenInclude(d => d.User)
            .AsNoTracking()
            .FirstAsync(p => p.Id == id, ct));
}
