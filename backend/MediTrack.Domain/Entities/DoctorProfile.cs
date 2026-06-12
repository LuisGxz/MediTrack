namespace MediTrack.Domain.Entities;

public class DoctorProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid UserId { get; init; }
    public required string Specialty { get; set; }
    public required string LicenseNumber { get; init; }
    public string? Bio { get; set; }
    public int SlotMinutes { get; set; } = 30;
    public bool IsActive { get; set; } = true;

    public User? User { get; init; }
    public ICollection<DoctorAvailability> Availabilities { get; init; } = [];
    public ICollection<Appointment> Appointments { get; init; } = [];
}
