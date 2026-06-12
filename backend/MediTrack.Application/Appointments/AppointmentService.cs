using FluentValidation;
using MediTrack.Application.Common;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Application.Doctors;
using MediTrack.Application.Notifications;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Appointments;

public record Actor(Guid UserId, UserRole Role, Guid? DoctorProfileId, Guid? PatientProfileId);

public class BookAppointmentValidator : AbstractValidator<BookAppointmentRequest>
{
    public BookAppointmentValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.DoctorProfileId).NotEmpty();
    }
}

public class AppointmentService(IAppDbContext db, DoctorService doctors, IClock clock, IValidator<BookAppointmentRequest> bookValidator)
{
    /// <summary>
    /// Books an appointment in a transaction; the overlap re-check inside the transaction is the
    /// concurrency guard against double-booking the same doctor slot.
    /// </summary>
    public async Task<AppointmentDto> BookAsync(Actor actor, BookAppointmentRequest request, CancellationToken ct = default)
    {
        await bookValidator.ValidateAndThrowAsync(request, ct);

        var patientProfileId = actor.Role switch
        {
            UserRole.Patient => actor.PatientProfileId
                ?? throw new ForbiddenException("No patient profile associated with this account."),
            UserRole.Admin => request.PatientProfileId
                ?? throw new ConflictException("Admins must specify the patient for the booking."),
            _ => throw new ForbiddenException("Doctors cannot book appointments.")
        };

        var doctor = await db.DoctorProfiles.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DoctorProfileId && d.IsActive, ct)
            ?? throw new NotFoundException("Doctor not found.");

        if (!await db.PatientProfiles.AnyAsync(p => p.Id == patientProfileId && p.IsActive, ct))
            throw new NotFoundException("Patient not found.");

        var startUtc = DateTime.SpecifyKind(request.StartUtc, DateTimeKind.Utc);
        if (startUtc <= clock.UtcNow)
            throw new ConflictException("Appointments cannot be booked in the past.");

        // The requested time must be one of the computed free slots (validates availability + collisions).
        var dayStart = startUtc.Date;
        var freeSlots = await doctors.GetFreeSlotsAsync(doctor.Id, dayStart, dayStart.AddDays(1), ct);
        if (!freeSlots.Any(s => s.StartUtc == startUtc))
            throw new ConflictException("The selected time is not an available slot for this doctor.");

        var appointment = new Appointment(patientProfileId, doctor.Id, startUtc, doctor.SlotMinutes, request.Reason);

        await db.ExecuteInTransactionAsync(async innerCt =>
        {
            // Re-check inside the transaction: another booking may have landed since the slot check.
            var endUtc = startUtc.AddMinutes(doctor.SlotMinutes);
            var collision = await db.Appointments.AnyAsync(a =>
                a.DoctorProfileId == doctor.Id
                && a.Status != AppointmentStatus.Cancelled
                && a.Status != AppointmentStatus.NoShow
                && a.ScheduledStartUtc < endUtc
                && startUtc < a.ScheduledStartUtc.AddMinutes(a.DurationMinutes), innerCt);

            if (collision)
                throw new ConflictException("The selected time was just taken. Please pick another slot.");

            db.Appointments.Add(appointment);
            await db.SaveChangesAsync(innerCt);
        }, ct);

        return await GetAsync(actor, appointment.Id, ct);
    }

    public async Task<PagedResult<AppointmentDto>> ListAsync(Actor actor, AppointmentQuery query, CancellationToken ct = default)
    {
        var q = db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .AsNoTracking()
            .AsQueryable();

        // Visibility by role: patients see their own, doctors their agenda, admins everything.
        q = actor.Role switch
        {
            UserRole.Patient => q.Where(a => a.PatientProfileId == actor.PatientProfileId),
            UserRole.Doctor => q.Where(a => a.DoctorProfileId == actor.DoctorProfileId),
            _ => q
        };

        if (query.FromUtc is { } from)
            q = q.Where(a => a.ScheduledStartUtc >= from);
        if (query.ToUtc is { } to)
            q = q.Where(a => a.ScheduledStartUtc < to);
        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<AppointmentStatus>(query.Status, true, out var status))
            q = q.Where(a => a.Status == status);
        if (query.DoctorProfileId is { } doctorId && actor.Role != UserRole.Doctor)
            q = q.Where(a => a.DoctorProfileId == doctorId);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var total = await q.CountAsync(ct);
        var items = await q
            .OrderBy(a => a.ScheduledStartUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<AppointmentDto>(items.Select(AppointmentDto.From).ToList(), page, pageSize, total);
    }

    public async Task<AppointmentDto> GetAsync(Actor actor, Guid id, CancellationToken ct = default)
    {
        var appointment = await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Appointment not found.");

        EnsureCanAccess(actor, appointment);
        return AppointmentDto.From(appointment);
    }

    public async Task<AppointmentDto> ConfirmAsync(Actor actor, Guid id, CancellationToken ct = default)
    {
        var appointment = await LoadForWriteAsync(id, ct);
        if (actor.Role == UserRole.Patient)
            throw new ForbiddenException("Patients cannot confirm appointments.");
        if (actor.Role == UserRole.Doctor && appointment.DoctorProfileId != actor.DoctorProfileId)
            throw new ForbiddenException("Doctors can only confirm their own appointments.");

        appointment.Confirm();
        StageNotifications(NotificationType.AppointmentConfirmed, appointment);
        await db.SaveChangesAsync(ct);
        return await GetAsync(actor, id, ct);
    }

    public async Task<AppointmentDto> CompleteAsync(Actor actor, Guid id, CancellationToken ct = default)
    {
        var appointment = await LoadForWriteAsync(id, ct);
        if (actor.Role == UserRole.Patient)
            throw new ForbiddenException("Patients cannot complete appointments.");
        if (actor.Role == UserRole.Doctor && appointment.DoctorProfileId != actor.DoctorProfileId)
            throw new ForbiddenException("Doctors can only complete their own appointments.");

        appointment.Complete();
        await db.SaveChangesAsync(ct);
        return await GetAsync(actor, id, ct);
    }

    public async Task<AppointmentDto> CancelAsync(Actor actor, Guid id, CancelAppointmentRequest request, CancellationToken ct = default)
    {
        var appointment = await LoadForWriteAsync(id, ct);
        EnsureCanAccess(actor, appointment);

        appointment.Cancel(request.Reason, clock.UtcNow);
        StageNotifications(NotificationType.AppointmentCancelled, appointment);
        await db.SaveChangesAsync(ct);
        return await GetAsync(actor, id, ct);
    }

    public async Task<AppointmentDto> MarkNoShowAsync(Actor actor, Guid id, CancellationToken ct = default)
    {
        var appointment = await LoadForWriteAsync(id, ct);
        if (actor.Role == UserRole.Patient)
            throw new ForbiddenException("Patients cannot mark no-shows.");
        if (actor.Role == UserRole.Doctor && appointment.DoctorProfileId != actor.DoctorProfileId)
            throw new ForbiddenException("Doctors can only mark their own appointments.");

        appointment.MarkNoShow(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return await GetAsync(actor, id, ct);
    }

    public async Task<AppointmentDto> RescheduleAsync(Actor actor, Guid id, RescheduleAppointmentRequest request, CancellationToken ct = default)
    {
        var appointment = await LoadForWriteAsync(id, ct);

        // Doctors do not reschedule (they cancel); patients only their own appointments.
        if (actor.Role == UserRole.Doctor)
            throw new ForbiddenException("Doctors cannot reschedule appointments. Cancel instead.");
        if (actor.Role == UserRole.Patient && appointment.PatientProfileId != actor.PatientProfileId)
            throw new ForbiddenException("You can only reschedule your own appointments.");

        var newStartUtc = DateTime.SpecifyKind(request.NewStartUtc, DateTimeKind.Utc);
        var dayStart = newStartUtc.Date;
        var freeSlots = await doctors.GetFreeSlotsAsync(appointment.DoctorProfileId, dayStart, dayStart.AddDays(1), ct);
        if (!freeSlots.Any(s => s.StartUtc == newStartUtc))
            throw new ConflictException("The selected time is not an available slot for this doctor.");

        appointment.Reschedule(newStartUtc, clock.UtcNow);
        StageNotifications(NotificationType.AppointmentRescheduled, appointment);
        await db.SaveChangesAsync(ct);
        return await GetAsync(actor, id, ct);
    }

    private async Task<Appointment> LoadForWriteAsync(Guid id, CancellationToken ct) =>
        await db.Appointments
            .Include(a => a.Patient!).ThenInclude(p => p.User)
            .Include(a => a.Doctor!).ThenInclude(d => d.User)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Appointment not found.");

    private void StageNotifications(NotificationType type, Appointment appointment)
    {
        if (appointment.Patient?.User is null || appointment.Doctor?.User is null)
            return;
        foreach (var notification in NotificationService.ForAppointmentEvent(
            type, appointment,
            appointment.Patient.User.Id, appointment.Doctor.User.Id,
            appointment.Patient.User.FullName, appointment.Doctor.User.FullName))
        {
            db.Notifications.Add(notification);
        }
    }

    private static void EnsureCanAccess(Actor actor, Appointment appointment)
    {
        var allowed = actor.Role switch
        {
            UserRole.Admin => true,
            UserRole.Doctor => appointment.DoctorProfileId == actor.DoctorProfileId,
            UserRole.Patient => appointment.PatientProfileId == actor.PatientProfileId,
            _ => false
        };
        if (!allowed)
            throw new ForbiddenException("You do not have access to this appointment.");
    }
}
