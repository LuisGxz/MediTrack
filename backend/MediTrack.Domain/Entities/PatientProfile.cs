namespace MediTrack.Domain.Entities;

public class PatientProfile
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid UserId { get; init; }
    public required string PatientCode { get; init; }
    public required DateOnly DateOfBirth { get; init; }
    public string? BloodType { get; set; }
    public string? AllergiesNote { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;

    public User? User { get; init; }
    public ICollection<Appointment> Appointments { get; init; } = [];
    public ICollection<MedicalRecordEntry> MedicalRecords { get; init; } = [];
    public ICollection<Prescription> Prescriptions { get; init; } = [];
}
