using MediTrack.Application.Appointments;
using MediTrack.Application.Common;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Audit;

public record AuditEntryDto(long Id, Guid UserId, string UserName, string UserRole, string Action, string ResourceType, Guid ResourceId, Guid? PatientProfileId, string? PatientName, string? IpAddress, DateTime OccurredAtUtc);

public record AuditQuery(Guid? UserId, Guid? PatientProfileId, string? Action, DateTime? FromUtc, DateTime? ToUtc, int Page = 1, int PageSize = 20);

/// <summary>Read-side of the audit trail. Admin-only (enforced here and at the controller).</summary>
public class AuditQueryService(IAppDbContext db)
{
    public async Task<PagedResult<AuditEntryDto>> SearchAsync(Actor actor, AuditQuery query, CancellationToken ct = default)
    {
        if (actor.Role != UserRole.Admin)
            throw new ForbiddenException("Only administrators can read the audit log.");

        var q = db.AccessAuditLogs.AsNoTracking().AsQueryable();

        if (query.UserId is { } userId)
            q = q.Where(l => l.UserId == userId);
        if (query.PatientProfileId is { } patientId)
            q = q.Where(l => l.PatientProfileId == patientId);
        if (!string.IsNullOrWhiteSpace(query.Action) && Enum.TryParse<AuditAction>(query.Action, true, out var action))
            q = q.Where(l => l.Action == action);
        if (query.FromUtc is { } from)
            q = q.Where(l => l.OccurredAtUtc >= from);
        if (query.ToUtc is { } to)
            q = q.Where(l => l.OccurredAtUtc < to);

        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var total = await q.CountAsync(ct);

        var items = await q
            .OrderByDescending(l => l.OccurredAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new AuditEntryDto(
                l.Id, l.UserId,
                db.Users.Where(u => u.Id == l.UserId).Select(u => u.FullName).FirstOrDefault() ?? "(deleted)",
                l.UserRole.ToString(), l.Action.ToString(), l.ResourceType, l.ResourceId,
                l.PatientProfileId,
                l.PatientProfileId == null
                    ? null
                    : db.PatientProfiles.Where(p => p.Id == l.PatientProfileId)
                        .Select(p => p.User!.FullName).FirstOrDefault(),
                l.IpAddress, l.OccurredAtUtc))
            .ToListAsync(ct);

        return new PagedResult<AuditEntryDto>(items, page, pageSize, total);
    }
}
