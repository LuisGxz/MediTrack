using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Application.Prescriptions;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Dashboard;

public record DoctorDashboardDto(
    int AppointmentsToday, int ConfirmedToday, int PendingToday, int CancelledToday,
    int PatientsThisWeek, int PrescriptionsToSign,
    List<AppointmentDto> TodaySchedule);

public record PatientDashboardDto(
    AppointmentDto? NextAppointment,
    List<AppointmentDto> Recent,
    int ActivePrescriptions);

public record AdminDashboardDto(
    int AppointmentsToday, int PendingConfirmation, int ActiveDoctors, int ActivePatients,
    List<AppointmentDto> TodayAll);

public class DashboardService(IAppDbContext db, PrescriptionService prescriptions, IClock clock)
{
    public async Task<DoctorDashboardDto> ForDoctorAsync(Actor actor, CancellationToken ct = default)
    {
        var doctorId = actor.DoctorProfileId
            ?? throw new ForbiddenException("Doctor dashboard requires a doctor profile.");

        var (dayStart, dayEnd) = TodayUtc();
        var weekStart = dayStart.AddDays(-(int)dayStart.DayOfWeek + 1);

        var today = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .Where(a => a.DoctorProfileId == doctorId && a.ScheduledStartUtc >= dayStart && a.ScheduledStartUtc < dayEnd)
            .OrderBy(a => a.ScheduledStartUtc)
            .AsNoTracking()
            .ToListAsync(ct);

        var patientsThisWeek = await db.Appointments
            .Where(a => a.DoctorProfileId == doctorId
                && a.ScheduledStartUtc >= weekStart && a.ScheduledStartUtc < weekStart.AddDays(7)
                && a.Status != AppointmentStatus.Cancelled)
            .Select(a => a.PatientProfileId)
            .Distinct()
            .CountAsync(ct);

        return new DoctorDashboardDto(
            today.Count,
            today.Count(a => a.Status == AppointmentStatus.Confirmed),
            today.Count(a => a.Status == AppointmentStatus.Pending),
            today.Count(a => a.Status == AppointmentStatus.Cancelled),
            patientsThisWeek,
            await prescriptions.CountDraftsForDoctorAsync(doctorId, ct),
            today.Select(AppointmentDto.From).ToList());
    }

    public async Task<PatientDashboardDto> ForPatientAsync(Actor actor, CancellationToken ct = default)
    {
        var patientId = actor.PatientProfileId
            ?? throw new ForbiddenException("Patient dashboard requires a patient profile.");
        var now = clock.UtcNow;

        var upcoming = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .Where(a => a.PatientProfileId == patientId
                && a.ScheduledStartUtc >= now
                && (a.Status == AppointmentStatus.Pending || a.Status == AppointmentStatus.Confirmed))
            .OrderBy(a => a.ScheduledStartUtc)
            .AsNoTracking()
            .FirstOrDefaultAsync(ct);

        var recent = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .Where(a => a.PatientProfileId == patientId)
            .OrderByDescending(a => a.ScheduledStartUtc)
            .Take(5)
            .AsNoTracking()
            .ToListAsync(ct);

        var activePrescriptions = await db.Prescriptions
            .CountAsync(p => p.PatientProfileId == patientId && p.Status == PrescriptionStatus.Signed, ct);

        return new PatientDashboardDto(
            upcoming is null ? null : AppointmentDto.From(upcoming),
            recent.Select(AppointmentDto.From).ToList(),
            activePrescriptions);
    }

    public async Task<AdminDashboardDto> ForAdminAsync(Actor actor, CancellationToken ct = default)
    {
        if (actor.Role != UserRole.Admin)
            throw new ForbiddenException("Admin dashboard is admin-only.");

        var (dayStart, dayEnd) = TodayUtc();

        var todayAll = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .Where(a => a.ScheduledStartUtc >= dayStart && a.ScheduledStartUtc < dayEnd)
            .OrderBy(a => a.ScheduledStartUtc)
            .AsNoTracking()
            .ToListAsync(ct);

        return new AdminDashboardDto(
            todayAll.Count,
            await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Pending && a.ScheduledStartUtc >= dayStart, ct),
            await db.DoctorProfiles.CountAsync(d => d.IsActive, ct),
            await db.PatientProfiles.CountAsync(p => p.IsActive, ct),
            todayAll.Select(AppointmentDto.From).ToList());
    }

    private (DateTime Start, DateTime End) TodayUtc()
    {
        var start = clock.UtcNow.Date;
        return (start, start.AddDays(1));
    }
}
