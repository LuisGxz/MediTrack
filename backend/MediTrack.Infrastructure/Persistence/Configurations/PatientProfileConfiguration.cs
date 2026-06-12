using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediTrack.Infrastructure.Persistence.Configurations;

public class PatientProfileConfiguration : IEntityTypeConfiguration<PatientProfile>
{
    public void Configure(EntityTypeBuilder<PatientProfile> builder)
    {
        builder.HasKey(p => p.Id);
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.Property(p => p.PatientCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(p => p.PatientCode).IsUnique();
        builder.Property(p => p.BloodType).HasMaxLength(5);
        builder.Property(p => p.AllergiesNote).HasMaxLength(500);
        builder.Property(p => p.Phone).HasMaxLength(30);
    }
}
