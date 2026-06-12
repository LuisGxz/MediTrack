using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediTrack.Infrastructure.Persistence.Configurations;

public class MedicalRecordEntryConfiguration : IEntityTypeConfiguration<MedicalRecordEntry>
{
    public void Configure(EntityTypeBuilder<MedicalRecordEntry> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Title).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Notes).HasMaxLength(4000).IsRequired();
        builder.Property(r => r.Diagnosis).HasMaxLength(500);
        builder.Property(r => r.WeightKg).HasPrecision(5, 2);

        builder.HasIndex(r => new { r.PatientProfileId, r.OccurredAtUtc }).IsDescending(false, true);

        builder.HasOne(r => r.Patient)
            .WithMany(p => p.MedicalRecords)
            .HasForeignKey(r => r.PatientProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Doctor)
            .WithMany()
            .HasForeignKey(r => r.DoctorProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(r => r.Appointment)
            .WithMany()
            .HasForeignKey(r => r.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
