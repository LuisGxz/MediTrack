using System.Security.Claims;
using MediTrack.Application.Appointments;
using MediTrack.Application.Common.Exceptions;
using MediTrack.Application.Common.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediTrack.Api.Infrastructure;

/// <summary>Resolves the authenticated principal into an Actor with its profile ids (scoped per request, cached).</summary>
public class ActorResolver(IAppDbContext db)
{
    private Actor? _cached;

    public async Task<Actor> ResolveAsync(ClaimsPrincipal principal, CancellationToken ct = default)
    {
        if (_cached is not null)
            return _cached;

        var userId = principal.GetUserId();
        var user = await db.Users
            .Include(u => u.DoctorProfile)
            .Include(u => u.PatientProfile)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException("User no longer exists.");

        _cached = new Actor(user.Id, user.Role, user.DoctorProfile?.Id, user.PatientProfile?.Id);
        return _cached;
    }
}
