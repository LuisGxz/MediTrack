using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MediTrack.Infrastructure.Persistence.Configurations;

public class AccessAuditLogConfiguration : IEntityTypeConfiguration<AccessAuditLog>
{
    public void Configure(EntityTypeBuilder<AccessAuditLog> builder)
    {
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedOnAdd();
        builder.Property(l => l.UserRole).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.Action).HasConversion<string>().HasMaxLength(30);
        builder.Property(l => l.ResourceType).HasMaxLength(50).IsRequired();
        builder.Property(l => l.IpAddress).HasMaxLength(45);

        builder.HasIndex(l => new { l.PatientProfileId, l.OccurredAtUtc }).IsDescending(false, true);
        builder.HasIndex(l => new { l.UserId, l.OccurredAtUtc }).IsDescending(false, true);

        // Append-only: no navigation back, no cascade — rows outlive everything.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(l => l.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
