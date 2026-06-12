using MediTrack.Domain.Entities;

namespace MediTrack.Application.Prescriptions;

public record PrescriptionItemDto(string DrugName, string Dose, string Frequency, int? DurationDays, string? Instructions)
{
    public static PrescriptionItemDto From(PrescriptionItem i) =>
        new(i.DrugName, i.Dose, i.Frequency, i.DurationDays, i.Instructions);
}

public record CreatePrescriptionRequest(Guid MedicalRecordEntryId, List<PrescriptionItemDto> Items);

public record PrescriptionDto(
    Guid Id,
    Guid PatientProfileId,
    string PatientName,
    string DoctorName,
    string Status,
    DateTime? SignedAtUtc,
    DateTime CreatedAtUtc,
    List<PrescriptionItemDto> Items)
{
    public static PrescriptionDto From(Prescription p) => new(
        p.Id, p.PatientProfileId,
        p.Patient?.User?.FullName ?? "",
        p.Doctor?.User?.FullName ?? "",
        p.Status.ToString(), p.SignedAtUtc, p.CreatedAtUtc,
        p.Items.Select(PrescriptionItemDto.From).ToList());
}
