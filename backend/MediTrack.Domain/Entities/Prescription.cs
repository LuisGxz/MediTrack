using MediTrack.Domain.Enums;
using MediTrack.Domain.Exceptions;

namespace MediTrack.Domain.Entities;

/// <summary>Draft prescriptions can be edited; once signed they are immutable.</summary>
public class Prescription
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid MedicalRecordEntryId { get; init; }
    public required Guid PatientProfileId { get; init; }
    public required Guid DoctorProfileId { get; init; }
    public PrescriptionStatus Status { get; private set; } = PrescriptionStatus.Draft;
    public DateTime? SignedAtUtc { get; private set; }
    public DateTime CreatedAtUtc { get; init; } = DateTime.UtcNow;

    public MedicalRecordEntry? RecordEntry { get; init; }
    public PatientProfile? Patient { get; init; }
    public DoctorProfile? Doctor { get; init; }
    public ICollection<PrescriptionItem> Items { get; init; } = [];

    public bool IsSigned => Status == PrescriptionStatus.Signed;

    public void AddItem(PrescriptionItem item)
    {
        EnsureDraft("add items to");
        Items.Add(item);
    }

    public void Sign(DateTime nowUtc)
    {
        EnsureDraft("sign");
        if (Items.Count == 0)
            throw new DomainException("A prescription must have at least one item before signing.");
        Status = PrescriptionStatus.Signed;
        SignedAtUtc = nowUtc;
    }

    private void EnsureDraft(string action)
    {
        if (IsSigned)
            throw new DomainException($"Cannot {action} a signed prescription. Signed prescriptions are immutable.");
    }
}
