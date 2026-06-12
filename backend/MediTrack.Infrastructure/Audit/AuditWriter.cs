using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using MediTrack.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace MediTrack.Infrastructure.Audit;

public class AuditWriter(IAppDbContext db, IClock clock, IHttpContextAccessor httpContextAccessor) : IAuditWriter
{
    public void Log(Actor actor, AuditAction action, string resourceType, Guid resourceId, Guid? patientProfileId)
    {
        db.AccessAuditLogs.Add(new AccessAuditLog
        {
            UserId = actor.UserId,
            UserRole = actor.Role,
            Action = action,
            ResourceType = resourceType,
            ResourceId = resourceId,
            PatientProfileId = patientProfileId,
            IpAddress = httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(),
            OccurredAtUtc = clock.UtcNow
        });
    }
}
