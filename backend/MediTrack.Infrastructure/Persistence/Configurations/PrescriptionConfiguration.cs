using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediTrack.Infrastructure.Persistence.Configurations;

public class PrescriptionConfiguration : IEntityTypeConfiguration<Prescription>
{
    public void Configure(EntityTypeBuilder<Prescription> builder)
    {
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(10);

        builder.HasIndex(p => new { p.PatientProfileId, p.CreatedAtUtc }).IsDescending(false, true);
        builder.HasIndex(p => new { p.DoctorProfileId, p.Status });

        builder.HasOne(p => p.RecordEntry)
            .WithMany(r => r.Prescriptions)
            .HasForeignKey(p => p.MedicalRecordEntryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Patient)
            .WithMany(pt => pt.Prescriptions)
            .HasForeignKey(p => p.PatientProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Doctor)
            .WithMany()
            .HasForeignKey(p => p.DoctorProfileId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(p => p.Items).AutoInclude();
    }
}
