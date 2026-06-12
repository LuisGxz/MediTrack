using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MediTrack.Infrastructure.Persistence;

/// <summary>Used only by `dotnet ef` at design time; never at runtime.</summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<MediTrackDbContext>
{
    public MediTrackDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MediTrackDbContext>()
            .UseSqlServer("Server=localhost;Database=MediTrack;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        return new MediTrackDbContext(options);
    }
}
