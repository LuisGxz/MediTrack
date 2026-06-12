using MediTrack.Application.Common.Interfaces;
using MediTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Infrastructure.Persistence;

public class MediTrackDbContext(DbContextOptions<MediTrackDbContext> options) : DbContext(options), IAppDbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<DoctorProfile> DoctorProfiles => Set<DoctorProfile>();
    public DbSet<PatientProfile> PatientProfiles => Set<PatientProfile>();
    public DbSet<DoctorAvailability> DoctorAvailabilities => Set<DoctorAvailability>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecordEntry> MedicalRecordEntries => Set<MedicalRecordEntry>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<PrescriptionItem> PrescriptionItems => Set<PrescriptionItem>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AccessAuditLog> AccessAuditLogs => Set<AccessAuditLog>();

    /// <summary>
    /// Runs the operation inside an explicit DB transaction, wrapped in the SQL Server
    /// retrying execution strategy (required when EnableRetryOnFailure is on).
    /// </summary>
    public Task ExecuteInTransactionAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        var strategy = Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(async ct =>
        {
            await using var transaction = await Database.BeginTransactionAsync(ct);
            await operation(ct);
            await transaction.CommitAsync(ct);
        }, cancellationToken);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // AccessAuditLog is append-only: reject any tracked modification or deletion at the door.
        var tampered = ChangeTracker.Entries<AccessAuditLog>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);
        if (tampered)
            throw new InvalidOperationException("AccessAuditLog entries are append-only and cannot be modified or deleted.");

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MediTrackDbContext).Assembly);

        // SQLite (tests) has no rowversion: give the token a static default so inserts work.
        if (Database.ProviderName?.Contains("Sqlite", StringComparison.Ordinal) == true)
        {
            modelBuilder.Entity<Appointment>().Property(a => a.RowVersion)
                .ValueGeneratedNever()
                .HasDefaultValue(new byte[8]);
        }
    }
}
