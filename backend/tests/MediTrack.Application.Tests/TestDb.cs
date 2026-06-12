using MediTrack.Application.Common.Interfaces;
using MediTrack.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Application.Tests;

/// <summary>
/// SQLite in-memory database per test (real SQL semantics: FKs, unique indexes, transactions).
/// RowVersion columns are not SQL Server rowversion here, but EF still tracks concurrency tokens.
/// </summary>
public sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection;
    public MediTrackDbContext Context { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<MediTrackDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new MediTrackDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}

public class FixedClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
}
