namespace MediTrack.Domain.Entities;

public class PrescriptionItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public required Guid PrescriptionId { get; init; }
    public required string DrugName { get; init; }
    public required string Dose { get; init; }
    public required string Frequency { get; init; }
    public int? DurationDays { get; init; }
    public string? Instructions { get; init; }

    public Prescription? Prescription { get; init; }
}
