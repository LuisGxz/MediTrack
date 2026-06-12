using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Doctors;

public class DoctorService(IAppDbContext db, IClock clock)
{
    public async Task<List<DoctorDto>> ListActiveAsync(CancellationToken ct = default) =>
        (await db.DoctorProfiles
            .Include(d => d.User)
            .Where(d => d.IsActive)
            .AsNoTracking()
            .ToListAsync(ct))
        .Select(DoctorDto.From)
        .OrderBy(d => d.FullName)
        .ToList();

    public async Task<DoctorDto> GetAsync(Guid doctorId, CancellationToken ct = default)
    {
        var doctor = await db.DoctorProfiles
            .Include(d => d.User)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == doctorId, ct)
            ?? throw new NotFoundException("Doctor not found.");
        return DoctorDto.From(doctor);
    }

    public async Task<List<AvailabilityBlockDto>> GetAvailabilityAsync(Guid doctorId, CancellationToken ct = default)
    {
        await EnsureDoctorExistsAsync(doctorId, ct);
        return (await db.DoctorAvailabilities
                .Where(a => a.DoctorProfileId == doctorId)
                .AsNoTracking()
                .ToListAsync(ct))
            .OrderBy(a => a.DayOfWeek).ThenBy(a => a.StartTime)
            .Select(AvailabilityBlockDto.From)
            .ToList();
    }

    /// <summary>Replaces the doctor's weekly availability. Caller (doctor itself or admin) is enforced at the controller.</summary>
    public async Task SetAvailabilityAsync(Guid doctorId, SetAvailabilityRequest request, CancellationToken ct = default)
    {
        await EnsureDoctorExistsAsync(doctorId, ct);

        var blocks = request.Blocks.Select(b =>
        {
            var block = new DoctorAvailability
            {
                DoctorProfileId = doctorId,
                DayOfWeek = b.DayOfWeek,
                StartTime = TimeOnly.Parse(b.StartTime),
                EndTime = TimeOnly.Parse(b.EndTime)
            };
            block.Validate();
            return block;
        }).ToList();

        // Reject overlapping blocks on the same day before touching the DB.
        foreach (var group in blocks.GroupBy(b => b.DayOfWeek))
        {
            var ordered = group.OrderBy(b => b.StartTime).ToList();
            for (var i = 1; i < ordered.Count; i++)
                if (ordered[i].StartTime < ordered[i - 1].EndTime)
                    throw new ConflictException($"Availability blocks overlap on {group.Key}.");
        }

        var existing = await db.DoctorAvailabilities
            .Where(a => a.DoctorProfileId == doctorId)
            .ToListAsync(ct);
        foreach (var old in existing)
            db.DoctorAvailabilities.Remove(old);
        foreach (var block in blocks)
            db.DoctorAvailabilities.Add(block);

        await db.SaveChangesAsync(ct);
    }

    public async Task<List<SlotDto>> GetFreeSlotsAsync(Guid doctorId, DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
    {
        if (toUtc <= fromUtc || (toUtc - fromUtc) > TimeSpan.FromDays(35))
            throw new ConflictException("Requested range must be positive and at most 35 days.");

        var doctor = await db.DoctorProfiles.AsNoTracking().FirstOrDefaultAsync(d => d.Id == doctorId && d.IsActive, ct)
            ?? throw new NotFoundException("Doctor not found.");

        var availability = await db.DoctorAvailabilities
            .Where(a => a.DoctorProfileId == doctorId)
            .AsNoTracking()
            .ToListAsync(ct);

        var appointments = await db.Appointments
            .Where(a => a.DoctorProfileId == doctorId
                && a.ScheduledStartUtc < toUtc
                && a.ScheduledStartUtc > fromUtc.AddDays(-1)
                && a.Status != AppointmentStatus.Cancelled
                && a.Status != AppointmentStatus.NoShow)
            .AsNoTracking()
            .ToListAsync(ct);

        return SlotCalculator.GetFreeSlots(doctor, availability, appointments, fromUtc, toUtc, clock.UtcNow);
    }

    private async Task EnsureDoctorExistsAsync(Guid doctorId, CancellationToken ct)
    {
        if (!await db.DoctorProfiles.AnyAsync(d => d.Id == doctorId, ct))
            throw new NotFoundException("Doctor not found.");
    }
}
