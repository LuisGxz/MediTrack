using MediTrack.Domain.Enums;

namespace MediTrack.Domain.Entities;

/// <summary>In-app notification. Copy is stored in both languages; the client picks per user setting.</summary>
public class Notification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid UserId { get; init; }
    public required NotificationType Type { get; init; }
    public required string TitleEn { get; init; }
    public required string TitleEs { get; init; }
    public required string BodyEn { get; init; }
    public required string BodyEs { get; init; }
    public bool IsRead { get; private set; }
    public Guid? RelatedAppointmentId { get; init; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    public User? User { get; init; }

    public void MarkRead() => IsRead = true;
}
