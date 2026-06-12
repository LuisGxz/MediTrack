using MediTrack.Application.Appointments;
using MediTrack.Domain.Enums;

namespace MediTrack.Application.Common.Interfaces;

/// <summary>
/// Cross-cutting audit trail for clinical data access. Called explicitly by clinical services:
/// every read or write of records/prescriptions MUST go through this.
/// Entries are staged on the current DbContext and persist with the service's SaveChanges.
/// </summary>
public interface IAuditWriter
{
    void Log(Actor actor, AuditAction action, string resourceType, Guid resourceId, Guid? patientProfileId);
}
