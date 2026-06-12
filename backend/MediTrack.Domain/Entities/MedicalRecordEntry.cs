namespace MediTrack.Domain.Entities;

/// <summary>Clinical consultation entry. Created by the attending doctor; never edited afterwards.</summary>
public class MedicalRecordEntry
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid PatientProfileId { get; init; }
    public required Guid DoctorProfileId { get; init; }
    public Guid? AppointmentId { get; init; }
    public required string Title { get; init; }
    public required string Notes { get; init; }
    public string? Diagnosis { get; init; }
    public int? BpSystolic { get; init; }
    public int? BpDiastolic { get; init; }
    public int? HeartRate { get; init; }
    public decimal? WeightKg { get; init; }
    public int? SpO2 { get; init; }
    public required DateTime OccurredAtUtc { get; init; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    public PatientProfile? Patient { get; init; }
    public DoctorProfile? Doctor { get; init; }
    public Appointment? Appointment { get; init; }
    public ICollection<Prescription> Prescriptions { get; init; } = [];
}
