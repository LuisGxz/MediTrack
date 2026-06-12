using MediTrack.Domain.Entities;

namespace MediTrack.Application.Records;

public record VitalsDto(int? BpSystolic, int? BpDiastolic, int? HeartRate, decimal? WeightKg, int? SpO2);

public record CreateRecordRequest(
    string Title,
    string Notes,
    string? Diagnosis,
    VitalsDto? Vitals,
    Guid? AppointmentId,
    DateTime? OccurredAtUtc);

public record RecordEntryDto(
    Guid Id,
    Guid PatientProfileId,
    string Title,
    string Notes,
    string? Diagnosis,
    VitalsDto Vitals,
    string DoctorName,
    string Specialty,
    DateTime OccurredAtUtc)
{
    public static RecordEntryDto From(MedicalRecordEntry r) => new(
        r.Id, r.PatientProfileId, r.Title, r.Notes, r.Diagnosis,
        new VitalsDto(r.BpSystolic, r.BpDiastolic, r.HeartRate, r.WeightKg, r.SpO2),
        r.Doctor?.User?.FullName ?? "", r.Doctor?.Specialty ?? "", r.OccurredAtUtc);
}

public record PatientSummaryDto(
    Guid Id,
    string PatientCode,
    string FullName,
    DateOnly DateOfBirth,
    string? BloodType,
    string? AllergiesNote,
    string? Phone,
    bool IsActive,
    DateTime? LastVisitUtc);

public record PatientDetailDto(
    Guid Id,
    string PatientCode,
    string FullName,
    string Email,
    DateOnly DateOfBirth,
    string? BloodType,
    string? AllergiesNote,
    string? Phone,
    bool IsActive);

public record PatientQuery(string? Search, int Page = 1, int PageSize = 20);
