using MediTrack.Application.Appointments;
using MediTrack.Application.Common;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Application.Records;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Patients;

/// <summary>
/// Demographic patient data (non-clinical). Admin CAN see this; doctors only their own patients.
/// Searches are audited so the trail shows who looked up whom.
/// </summary>
public class PatientService(IAppDbContext db, IAuditWriter audit)
{
    public async Task<PagedResult<PatientSummaryDto>> SearchAsync(Actor actor, PatientQuery query, CancellationToken ct = default)
    {
        var q = db.PatientProfiles
            .Include(p => p.User)
            .AsNoTracking()
            .AsQueryable();

        q = actor.Role switch
        {
            UserRole.Admin => q,
            UserRole.Doctor => q.Where(p => db.Appointments.Any(a =>
                a.PatientProfileId == p.Id && a.DoctorProfileId == actor.DoctorProfileId)),
            _ => throw new ForbiddenException("Patients cannot browse the patient registry.")
        };

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(p => p.User!.FullName.Contains(term) || p.PatientCode.Contains(term));
        }

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var total = await q.CountAsync(ct);

        var items = await q
            .OrderBy(p => p.User!.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PatientSummaryDto(
                p.Id, p.PatientCode, p.User!.FullName, p.DateOfBirth, p.BloodType,
                p.AllergiesNote, p.Phone, p.IsActive,
                db.Appointments
                    .Where(a => a.PatientProfileId == p.Id && a.Status == AppointmentStatus.Completed)
                    .Max(a => (DateTime?)a.ScheduledStartUtc)))
            .ToListAsync(ct);

        audit.Log(actor, AuditAction.PatientListViewed, "Patient", Guid.Empty, null);
        await db.SaveChangesAsync(ct);

        return new PagedResult<PatientSummaryDto>(items, page, pageSize, total);
    }

    public async Task<PatientDetailDto> GetAsync(Actor actor, Guid patientProfileId, CancellationToken ct = default)
    {
        var allowed = actor.Role switch
        {
            UserRole.Admin => true,
            UserRole.Patient => actor.PatientProfileId == patientProfileId,
            UserRole.Doctor => await db.Appointments.AnyAsync(a =>
                a.PatientProfileId == patientProfileId && a.DoctorProfileId == actor.DoctorProfileId, ct),
            _ => false
        };
        if (!allowed)
            throw new ForbiddenException("You do not have access to this patient.");

        var p = await db.PatientProfiles
            .Include(x => x.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == patientProfileId, ct)
            ?? throw new NotFoundException("Patient not found.");

        audit.Log(actor, AuditAction.PatientViewed, "Patient", patientProfileId, patientProfileId);
        await db.SaveChangesAsync(ct);

        return new PatientDetailDto(p.Id, p.PatientCode, p.User!.FullName, p.User.Email,
            p.DateOfBirth, p.BloodType, p.AllergiesNote, p.Phone, p.IsActive);
    }
}
