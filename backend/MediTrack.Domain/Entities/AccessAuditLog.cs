using MediTrack.Domain.Enums;

namespace MediTrack.Domain.Entities;

/// <summary>
/// Append-only audit trail of every access to clinical data.
/// All properties are init-only on purpose: the application can never update or delete entries.
/// </summary>
public class AccessAuditLog
{
    public long Id { get; init; }
    public required Guid UserId { get; init; }
    public required UserRole UserRole { get; init; }
    public required AuditAction Action { get; init; }
    public required string ResourceType { get; init; }
    public required Guid ResourceId { get; init; }
    public Guid? PatientProfileId { get; init; }
    public string? IpAddress { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
}
